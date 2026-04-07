using System.IO;
using System.Security.Cryptography;
using System.Text;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Servicios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="RefrescarTokenCasoDeUso"/>.
/// </summary>
public class RefrescarTokenCasoDeUsoPruebasUnitarias
{
    private const string MensajeRefreshInvalido = "Refresh token inválido o expirado.";
    private const string MensajeUsuarioNoEncontrado = "Usuario no encontrado.";
    private const string MensajeUsuarioInactivo = "Usuario inactivo.";
    private const string MensajeErrorGenerico = "Error al refrescar token. Intente nuevamente.";
    private const string RefreshTokenPlano = "refresh-token-de-prueba";
    private const string AccessTokenGenerado = "access-nuevo";
    private const string RefreshTokenNuevo = "refresh-nuevo";

    /// <summary>
    /// Sin token en base de datos debe fallar y registrar intento de refresco fallido.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_TokenNoEncontradoEnBd_DebeDevolverFallo()
    {
        var hash = CalcularHashSha256(RefreshTokenPlano);
        var mockRepo = new Mock<IRefreshTokenRepositorio>();
        mockRepo.Setup(r => r.ObtenerTokenActivoPorHashAsync(hash, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken?)null);
        var mockHistorial = new Mock<IUsuarioHistorialAccesoRepositorio>();
        mockHistorial.Setup(h => h.RegistrarEventoAsync(It.IsAny<UsuarioHistorialAcceso>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var bundle = CrearBundleBasico(repositorioToken: mockRepo.Object, historial: mockHistorial.Object);
        var casoDeUso = new RefrescarTokenCasoDeUso(bundle, CrearLogger().Object, new Mock<IAuditoriaPort>().Object);

        var resultado = await casoDeUso.EjecutarAsync(new RefrescarTokenSolicitud(RefreshTokenPlano), "ip", "ua", "c1");

        Assert.False(resultado.EsExitoso);
        Assert.Contains(MensajeRefreshInvalido, resultado.Errores);
        mockHistorial.Verify(
            h => h.RegistrarEventoAsync(
                It.Is<UsuarioHistorialAcceso>(e => e.TipoEvento == TipoEventoAuditoria.TokenRefreshFailed.ToStringValue()),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Token revocado en base de datos debe tratarse como inválido.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_TokenRevocadoEnBd_DebeDevolverFallo()
    {
        var hash = CalcularHashSha256(RefreshTokenPlano);
        var tokenBd = new RefreshToken
        {
            IdRefreshToken = Guid.NewGuid(),
            IdUsuario = Guid.NewGuid(),
            EstaRevocado = true
        };
        var mockRepo = new Mock<IRefreshTokenRepositorio>();
        mockRepo.Setup(r => r.ObtenerTokenActivoPorHashAsync(hash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tokenBd);
        var mockHistorial = new Mock<IUsuarioHistorialAccesoRepositorio>();
        mockHistorial.Setup(h => h.RegistrarEventoAsync(It.IsAny<UsuarioHistorialAcceso>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var bundle = CrearBundleBasico(repositorioToken: mockRepo.Object, historial: mockHistorial.Object);
        var casoDeUso = new RefrescarTokenCasoDeUso(bundle, CrearLogger().Object, new Mock<IAuditoriaPort>().Object);

        var resultado = await casoDeUso.EjecutarAsync(new RefrescarTokenSolicitud(RefreshTokenPlano), "ip", "ua", "c2");

        Assert.False(resultado.EsExitoso);
        Assert.Contains(MensajeRefreshInvalido, resultado.Errores);
    }

    /// <summary>
    /// Token válido en BD pero no presente en Redis debe fallar con el mismo mensaje de token inválido.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_TokenValidoEnBdPeroAusenteEnRedis_DebeDevolverFallo()
    {
        var idUsuario = Guid.NewGuid();
        var hash = CalcularHashSha256(RefreshTokenPlano);
        var tokenBd = new RefreshToken
        {
            IdRefreshToken = Guid.NewGuid(),
            IdUsuario = idUsuario,
            EstaRevocado = false
        };
        var mockRepo = new Mock<IRefreshTokenRepositorio>();
        mockRepo.Setup(r => r.ObtenerTokenActivoPorHashAsync(hash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tokenBd);
        var mockOAuth = new Mock<IServicioEstadoOAuth>();
        mockOAuth.Setup(o => o.ObtenerYEliminarRefreshTokenAsync(RefreshTokenPlano, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)null);
        var bundle = CrearBundleBasico(repositorioToken: mockRepo.Object, servicioEstadoOAuth: mockOAuth.Object);
        var casoDeUso = new RefrescarTokenCasoDeUso(bundle, CrearLogger().Object, new Mock<IAuditoriaPort>().Object);

        var resultado = await casoDeUso.EjecutarAsync(new RefrescarTokenSolicitud(RefreshTokenPlano), "ip", "ua", "c3");

        Assert.False(resultado.EsExitoso);
        Assert.Contains(MensajeRefreshInvalido, resultado.Errores);
    }

    /// <summary>
    /// Usuario inexistente tras validar Redis debe fallar con mensaje explícito.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioNoEncontradoTrasRedis_DebeDevolverFallo()
    {
        var idUsuario = Guid.NewGuid();
        var hash = CalcularHashSha256(RefreshTokenPlano);
        var tokenBd = new RefreshToken
        {
            IdRefreshToken = Guid.NewGuid(),
            IdUsuario = idUsuario,
            IdSesion = Guid.NewGuid(),
            EstaRevocado = false
        };
        var mockRepo = new Mock<IRefreshTokenRepositorio>();
        mockRepo.Setup(r => r.ObtenerTokenActivoPorHashAsync(hash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tokenBd);
        var mockOAuth = new Mock<IServicioEstadoOAuth>();
        mockOAuth.Setup(o => o.ObtenerYEliminarRefreshTokenAsync(RefreshTokenPlano, It.IsAny<CancellationToken>()))
            .ReturnsAsync(idUsuario);
        var mockCliente = new Mock<IServicioClienteUsuarios>();
        mockCliente.Setup(c => c.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioDto?)null);
        var mockSesionRepo = new Mock<ISesionRepositorio>();
        mockSesionRepo.Setup(s => s.ActualizarUltimaActividadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var bundle = CrearBundleBasico(
            repositorioToken: mockRepo.Object,
            servicioEstadoOAuth: mockOAuth.Object,
            servicioClienteUsuarios: mockCliente.Object,
            repositorioSesion: mockSesionRepo.Object);
        var casoDeUso = new RefrescarTokenCasoDeUso(bundle, CrearLogger().Object, new Mock<IAuditoriaPort>().Object);

        var resultado = await casoDeUso.EjecutarAsync(new RefrescarTokenSolicitud(RefreshTokenPlano), "ip", "ua", "c4");

        Assert.False(resultado.EsExitoso);
        Assert.Contains(MensajeUsuarioNoEncontrado, resultado.Errores);
    }

    /// <summary>
    /// Usuario inactivo debe fallar sin generar nuevos tokens.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioInactivo_DebeDevolverFallo()
    {
        var idUsuario = Guid.NewGuid();
        var hash = CalcularHashSha256(RefreshTokenPlano);
        var tokenBd = new RefreshToken
        {
            IdRefreshToken = Guid.NewGuid(),
            IdUsuario = idUsuario,
            EstaRevocado = false
        };
        var usuarioInactivo = new UsuarioDto(
            idUsuario,
            "x@y.com",
            "N",
            "A",
            "N A",
            "INTERNO",
            null,
            false,
            null);
        var mockRepo = new Mock<IRefreshTokenRepositorio>();
        mockRepo.Setup(r => r.ObtenerTokenActivoPorHashAsync(hash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tokenBd);
        var mockOAuth = new Mock<IServicioEstadoOAuth>();
        mockOAuth.Setup(o => o.ObtenerYEliminarRefreshTokenAsync(RefreshTokenPlano, It.IsAny<CancellationToken>()))
            .ReturnsAsync(idUsuario);
        var mockCliente = new Mock<IServicioClienteUsuarios>();
        mockCliente.Setup(c => c.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioInactivo);
        var mockGenerador = new Mock<IServicioGeneradorToken>();
        var bundle = CrearBundleBasico(
            repositorioToken: mockRepo.Object,
            servicioEstadoOAuth: mockOAuth.Object,
            servicioClienteUsuarios: mockCliente.Object,
            servicioGeneradorToken: mockGenerador.Object);
        var casoDeUso = new RefrescarTokenCasoDeUso(bundle, CrearLogger().Object, new Mock<IAuditoriaPort>().Object);

        var resultado = await casoDeUso.EjecutarAsync(new RefrescarTokenSolicitud(RefreshTokenPlano), "ip", "ua", "c5");

        Assert.False(resultado.EsExitoso);
        Assert.Contains(MensajeUsuarioInactivo, resultado.Errores);
        mockGenerador.Verify(
            g => g.GenerarAccessToken(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<Guid?>(), It.IsAny<int?>()),
            Times.Never);
    }

    /// <summary>
    /// Flujo completo exitoso: rota refresh token, persiste y devuelve respuesta coherente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DatosConsistentes_DebeDevolverTokensYRegistrarExito()
    {
        var idUsuario = Guid.NewGuid();
        var idSesion = Guid.NewGuid();
        var idRefreshAnterior = Guid.NewGuid();
        var hash = CalcularHashSha256(RefreshTokenPlano);
        var tokenBd = new RefreshToken
        {
            IdRefreshToken = idRefreshAnterior,
            IdUsuario = idUsuario,
            IdSesion = idSesion,
            EstaRevocado = false
        };
        var usuario = new UsuarioDto(
            idUsuario,
            "ok@y.com",
            "N",
            "A",
            "N A",
            "INTERNO",
            null,
            true,
            5);
        var mockRepo = new Mock<IRefreshTokenRepositorio>();
        mockRepo.Setup(r => r.ObtenerTokenActivoPorHashAsync(hash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tokenBd);
        mockRepo.Setup(r => r.GuardarRefreshTokenAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken t, CancellationToken _) => t);
        var mockOAuth = new Mock<IServicioEstadoOAuth>();
        mockOAuth.Setup(o => o.ObtenerYEliminarRefreshTokenAsync(RefreshTokenPlano, It.IsAny<CancellationToken>()))
            .ReturnsAsync(idUsuario);
        mockOAuth.Setup(o => o.GuardarRefreshTokenAsync(
                RefreshTokenNuevo,
                idUsuario,
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var mockCliente = new Mock<IServicioClienteUsuarios>();
        mockCliente.Setup(c => c.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        var mockSesionRepo = new Mock<ISesionRepositorio>();
        mockSesionRepo.Setup(s => s.ActualizarUltimaActividadAsync(idSesion, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var mockGenerador = new Mock<IServicioGeneradorToken>();
        mockGenerador.Setup(g => g.GenerarAccessToken(
                idUsuario,
                usuario.Correo,
                usuario.TipoUsuario,
                usuario.IdCompania,
                usuario.NombreCompleto,
                null,
                usuario.IdAffinity))
            .Returns(AccessTokenGenerado);
        mockGenerador.Setup(g => g.GenerarRefreshToken()).Returns(RefreshTokenNuevo);
        var mockProveedorJwt = new Mock<IProveedorConfiguracionJwt>();
        mockProveedorJwt.Setup(p => p.ObtenerRefreshTokenExpirationMinutesAsync()).ReturnsAsync(120);
        mockProveedorJwt.Setup(p => p.ObtenerAccessTokenExpirationMinutesAsync()).ReturnsAsync(15);
        var mockHistorial = new Mock<IUsuarioHistorialAccesoRepositorio>();
        mockHistorial.Setup(h => h.RegistrarEventoAsync(It.IsAny<UsuarioHistorialAcceso>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var mockAuditoria = new Mock<IAuditoriaPort>();
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()))
            .Returns(Task.CompletedTask);
        var bundle = CrearBundleBasico(
            repositorioToken: mockRepo.Object,
            servicioEstadoOAuth: mockOAuth.Object,
            servicioClienteUsuarios: mockCliente.Object,
            repositorioSesion: mockSesionRepo.Object,
            servicioGeneradorToken: mockGenerador.Object,
            proveedorJwt: mockProveedorJwt.Object,
            historial: mockHistorial.Object);
        var casoDeUso = new RefrescarTokenCasoDeUso(bundle, CrearLogger().Object, mockAuditoria.Object);

        var resultado = await casoDeUso.EjecutarAsync(new RefrescarTokenSolicitud(RefreshTokenPlano), "10.0.0.2", "agente", "c6");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(AccessTokenGenerado, resultado.Valor!.AccessToken);
        Assert.Equal(RefreshTokenNuevo, resultado.Valor.RefreshToken);
        Assert.Equal(15 * 60, resultado.Valor.ExpiresIn);
        Assert.Equal(usuario.Correo, resultado.Valor.Usuario.Correo);
        mockRepo.Verify(r => r.GuardarRefreshTokenAsync(
            It.Is<RefreshToken>(t => t.IdTokenPredecesor == idRefreshAnterior && t.TokenHash == CalcularHashSha256(RefreshTokenNuevo)),
            It.IsAny<CancellationToken>()), Times.Once);
        mockHistorial.Verify(
            h => h.RegistrarEventoAsync(
                It.Is<UsuarioHistorialAcceso>(e => e.TipoEvento == TipoEventoAuditoria.TokenRefreshSuccess.ToStringValue()),
                It.IsAny<CancellationToken>()),
            Times.Once);
        mockAuditoria.Verify(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()), Times.Once);
    }

    /// <summary>
    /// Error inesperado al guardar el nuevo token debe loguear y devolver fallo genérico.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ErrorAlGuardarNuevoToken_DebeLoguearYDevolverFalloGenerico()
    {
        var idUsuario = Guid.NewGuid();
        var hash = CalcularHashSha256(RefreshTokenPlano);
        var tokenBd = new RefreshToken
        {
            IdRefreshToken = Guid.NewGuid(),
            IdUsuario = idUsuario,
            EstaRevocado = false
        };
        var usuario = new UsuarioDto(
            idUsuario,
            "ok@y.com",
            "N",
            "A",
            "N A",
            "INTERNO",
            null,
            true,
            null);
        var mockRepo = new Mock<IRefreshTokenRepositorio>();
        mockRepo.Setup(r => r.ObtenerTokenActivoPorHashAsync(hash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tokenBd);
        mockRepo.Setup(r => r.GuardarRefreshTokenAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("disco lleno"));
        var mockOAuth = new Mock<IServicioEstadoOAuth>();
        mockOAuth.Setup(o => o.ObtenerYEliminarRefreshTokenAsync(RefreshTokenPlano, It.IsAny<CancellationToken>()))
            .ReturnsAsync(idUsuario);
        var mockCliente = new Mock<IServicioClienteUsuarios>();
        mockCliente.Setup(c => c.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        var mockGenerador = new Mock<IServicioGeneradorToken>();
        mockGenerador.Setup(g => g.GenerarAccessToken(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<Guid?>(), It.IsAny<int?>()))
            .Returns(AccessTokenGenerado);
        mockGenerador.Setup(g => g.GenerarRefreshToken()).Returns(RefreshTokenNuevo);
        var mockProveedorJwt = new Mock<IProveedorConfiguracionJwt>();
        mockProveedorJwt.Setup(p => p.ObtenerRefreshTokenExpirationMinutesAsync()).ReturnsAsync(60);
        mockProveedorJwt.Setup(p => p.ObtenerAccessTokenExpirationMinutesAsync()).ReturnsAsync(10);
        var bundle = CrearBundleBasico(
            repositorioToken: mockRepo.Object,
            servicioEstadoOAuth: mockOAuth.Object,
            servicioClienteUsuarios: mockCliente.Object,
            servicioGeneradorToken: mockGenerador.Object,
            proveedorJwt: mockProveedorJwt.Object);
        var logger = CrearLogger();
        var casoDeUso = new RefrescarTokenCasoDeUso(bundle, logger.Object, new Mock<IAuditoriaPort>().Object);

        var resultado = await casoDeUso.EjecutarAsync(new RefrescarTokenSolicitud(RefreshTokenPlano), "ip", "ua", "c7");

        Assert.False(resultado.EsExitoso);
        Assert.Contains(MensajeErrorGenerico, resultado.Errores);
        logger.Verify(
            l => l.Error("Error al refrescar token", It.IsAny<Exception>()),
            Times.Once);
    }

    private static IServiciosRefrescoToken CrearBundleBasico(
        IRefreshTokenRepositorio? repositorioToken = null,
        IServicioEstadoOAuth? servicioEstadoOAuth = null,
        IServicioGeneradorToken? servicioGeneradorToken = null,
        IServicioClienteUsuarios? servicioClienteUsuarios = null,
        ISesionRepositorio? repositorioSesion = null,
        IUsuarioHistorialAccesoRepositorio? historial = null,
        IProveedorConfiguracionJwt? proveedorJwt = null)
    {
        var mock = new Mock<IServiciosRefrescoToken>();
        mock.Setup(x => x.RepositorioTokenRefresco).Returns(repositorioToken ?? new Mock<IRefreshTokenRepositorio>().Object);
        mock.Setup(x => x.ServicioEstadoOAuth).Returns(servicioEstadoOAuth ?? new Mock<IServicioEstadoOAuth>().Object);
        mock.Setup(x => x.ServicioGeneradorToken).Returns(servicioGeneradorToken ?? new Mock<IServicioGeneradorToken>().Object);
        mock.Setup(x => x.ServicioClienteUsuarios).Returns(servicioClienteUsuarios ?? new Mock<IServicioClienteUsuarios>().Object);
        mock.Setup(x => x.RepositorioSesion).Returns(repositorioSesion ?? new Mock<ISesionRepositorio>().Object);
        mock.Setup(x => x.RepositorioHistorialAccesoUsuario).Returns(historial ?? new Mock<IUsuarioHistorialAccesoRepositorio>().Object);
        mock.Setup(x => x.ProveedorJwt).Returns(proveedorJwt ?? new Mock<IProveedorConfiguracionJwt>().Object);
        return mock.Object;
    }

    private static Mock<ILoggerPort> CrearLogger()
    {
        return new Mock<ILoggerPort>();
    }

    private static string CalcularHashSha256(string entrada)
    {
        var bytes = Encoding.UTF8.GetBytes(entrada);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
