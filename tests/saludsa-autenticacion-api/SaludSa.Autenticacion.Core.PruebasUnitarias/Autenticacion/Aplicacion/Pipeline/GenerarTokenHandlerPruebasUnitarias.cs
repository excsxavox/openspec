using System.IO;
using System.Security.Cryptography;
using System.Text;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Pruebas unitarias para <see cref="GenerarTokenHandler"/>.
/// </summary>
public class GenerarTokenHandlerPruebasUnitarias
{
    /// <summary>
    /// Sin usuario en contexto no debe generar tokens.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinUsuario_NoDebeGenerar()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("x@test.com", null, null);
        var generador = new Mock<IServicioGeneradorToken>();
        var handler = CrearHandler(generador);

        await handler.ManejarAsync(contexto);

        generador.Verify(g => g.GenerarAccessToken(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<Guid?>(), It.IsAny<int?>()), Times.Never);
        Assert.Null(contexto.AccessToken);
    }

    /// <summary>
    /// Contexto válido debe generar access/refresh, Redis, BD y fijar <see cref="CallbackContexto.IdRefreshToken"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ContextoValido_DebePersistirYAsignarTokens()
    {
        var idUsuario = Guid.NewGuid();
        var usuario = new UsuarioDto(idUsuario, "g@test.com", "A", "B", "A B", "INTERNO", null, true, 9);
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.Usuario = usuario;
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("g@test.com", "Nombre Graph", null);
        contexto.IpOrigen = "192.168.1.1";

        const string access = "jwt-access";
        const string refresh = "refresh-xyz";
        var generador = new Mock<IServicioGeneradorToken>();
        generador.Setup(g => g.GenerarAccessToken(
                idUsuario,
                "g@test.com",
                "INTERNO",
                null,
                "Nombre Graph",
                null,
                9))
            .Returns(access);
        generador.Setup(g => g.GenerarRefreshToken()).Returns(refresh);

        var oauth = new Mock<IServicioEstadoOAuth>();
        oauth.Setup(o => o.GuardarRefreshTokenAsync(refresh, idUsuario, It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        RefreshToken? entidadGuardada = null;
        var refreshRepo = new Mock<IRefreshTokenRepositorio>();
        refreshRepo.Setup(r => r.GuardarRefreshTokenAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken t, CancellationToken _) =>
            {
                entidadGuardada = t;
                return t;
            });

        var proveedor = new Mock<IProveedorConfiguracionJwt>();
        proveedor.Setup(p => p.ObtenerRefreshTokenExpirationMinutesAsync()).ReturnsAsync(90);

        var logger = new Mock<ILoggerPort>();
        var handler = new GenerarTokenHandler(
            generador.Object,
            oauth.Object,
            refreshRepo.Object,
            proveedor.Object,
            logger.Object);

        await handler.ManejarAsync(contexto);

        Assert.Empty(contexto.Errores);
        Assert.Equal(access, contexto.AccessToken);
        Assert.Equal(refresh, contexto.RefreshToken);
        Assert.NotNull(contexto.IdRefreshToken);
        Assert.NotNull(entidadGuardada);
        Assert.Equal(CalcularHashSha256(refresh), entidadGuardada!.TokenHash);
        Assert.Equal(idUsuario, entidadGuardada.IdUsuario);
        oauth.Verify(o => o.GuardarRefreshTokenAsync(refresh, idUsuario, TimeSpan.FromMinutes(90), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Error al guardar debe loguear y agregar error al contexto.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ErrorAlGuardar_DebeAgregarError()
    {
        var usuario = new UsuarioDto(Guid.NewGuid(), "e@test.com", "A", "B", null, "INTERNO", null, true, null);
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.Usuario = usuario;
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("e@test.com", null, null);
        var generador = new Mock<IServicioGeneradorToken>();
        generador.Setup(g => g.GenerarAccessToken(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<Guid?>(), It.IsAny<int?>()))
            .Returns("a");
        generador.Setup(g => g.GenerarRefreshToken()).Returns("r");
        var oauth = new Mock<IServicioEstadoOAuth>();
        oauth.Setup(o => o.GuardarRefreshTokenAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("fallo"));
        var refreshRepo = new Mock<IRefreshTokenRepositorio>();
        var proveedor = new Mock<IProveedorConfiguracionJwt>();
        proveedor.Setup(p => p.ObtenerRefreshTokenExpirationMinutesAsync()).ReturnsAsync(60);
        var logger = new Mock<ILoggerPort>();
        var handler = new GenerarTokenHandler(
            generador.Object,
            oauth.Object,
            refreshRepo.Object,
            proveedor.Object,
            logger.Object);

        await handler.ManejarAsync(contexto);

        Assert.Contains(contexto.Errores, e => e.Contains("tokens", StringComparison.OrdinalIgnoreCase));
        logger.Verify(l => l.Error("Error al generar o guardar tokens", It.IsAny<Exception>()), Times.Once);
    }

    private static GenerarTokenHandler CrearHandler(Mock<IServicioGeneradorToken> generador)
    {
        return new GenerarTokenHandler(
            generador.Object,
            new Mock<IServicioEstadoOAuth>().Object,
            new Mock<IRefreshTokenRepositorio>().Object,
            new Mock<IProveedorConfiguracionJwt>().Object,
            new Mock<ILoggerPort>().Object);
    }

    private static string CalcularHashSha256(string entrada)
    {
        var bytes = Encoding.UTF8.GetBytes(entrada);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
