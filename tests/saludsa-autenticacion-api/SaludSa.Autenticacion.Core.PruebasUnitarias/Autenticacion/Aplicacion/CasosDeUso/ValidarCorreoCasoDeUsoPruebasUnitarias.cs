using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ValidarCorreoCasoDeUso"/>.
/// </summary>
public class ValidarCorreoCasoDeUsoPruebasUnitarias
{
    private const string MensajeFormatoCorreoInvalido = "El formato del correo electrónico es inválido";
    private const string MensajeUsuarioInactivo = "El usuario no está activo en el sistema";
    private const string CorreoPrueba = "usuario@ejemplo.com";
    private const string UrlOAuthPrueba = "https://login.microsoftonline.com/autorizar";
    private const string RedirectInterno = "https://app/callback-interno";
    private const string RedirectExterno = "https://app/callback-externo";
    private const string StatePrueba = "state-prueba";
    private const string NoncePrueba = "nonce-prueba";
    private const string CodeVerifierPrueba = "code-verifier";
    private const string CodeChallengePrueba = "code-challenge";

    /// <summary>
    /// Cuando el validador rechaza el formato, debe lanzar <see cref="ValidacionDominioException"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CorreoConFormatoInvalido_DebeLanzarValidacionDominioException()
    {
        var validador = new Mock<IValidadorCorreoServicio>();
        validador.Setup(v => v.ValidarFormato(It.IsAny<string>())).Returns(false);
        var casoDeUso = CrearCasoDeUso(validadorCorreo: validador.Object);

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            casoDeUso.EjecutarAsync(new ValidarCorreoSolicitud("no-es-correo")));

        Assert.Equal(MensajeFormatoCorreoInvalido, ex.Message);
    }

    /// <summary>
    /// Cuando no existe usuario para el correo, debe lanzar <see cref="UsuarioNoEncontradoException"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioInexistente_DebeLanzarUsuarioNoEncontradoException()
    {
        var correoLimpio = CorreoPrueba;
        var validador = new Mock<IValidadorCorreoServicio>();
        validador.Setup(v => v.ValidarFormato(It.IsAny<string>())).Returns(true);
        var cliente = new Mock<IServicioClienteUsuarios>();
        cliente.Setup(c => c.ObtenerPorCorreoAsync(correoLimpio, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioDto?)null);
        var casoDeUso = CrearCasoDeUso(validadorCorreo: validador.Object, servicioClienteUsuarios: cliente.Object);

        var ex = await Assert.ThrowsAsync<UsuarioNoEncontradoException>(() =>
            casoDeUso.EjecutarAsync(new ValidarCorreoSolicitud(correoLimpio)));

        Assert.Contains(correoLimpio, ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Cuando el usuario existe pero no está activo, debe lanzar <see cref="ValidacionDominioException"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioInactivo_DebeLanzarValidacionDominioException()
    {
        var idUsuario = Guid.NewGuid();
        var usuarioInactivo = CrearUsuarioDto(idUsuario, CorreoPrueba, activo: false);
        var validador = new Mock<IValidadorCorreoServicio>();
        validador.Setup(v => v.ValidarFormato(It.IsAny<string>())).Returns(true);
        var cliente = new Mock<IServicioClienteUsuarios>();
        cliente.Setup(c => c.ObtenerPorCorreoAsync(CorreoPrueba, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioInactivo);
        var casoDeUso = CrearCasoDeUso(validadorCorreo: validador.Object, servicioClienteUsuarios: cliente.Object);

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            casoDeUso.EjecutarAsync(new ValidarCorreoSolicitud(CorreoPrueba)));

        Assert.Equal(MensajeUsuarioInactivo, ex.Message);
    }

    /// <summary>
    /// Usuario interno activo: usa configuración interna, guarda sesión y devuelve URL y metadatos esperados.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioInternoActivo_DebeUsarConfiguracionInternaYGuardarSesion()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var usuario = CrearUsuarioDto(idUsuario, CorreoPrueba, tipoUsuario: "INTERNO", idCompania: idCompania);
        var validador = new Mock<IValidadorCorreoServicio>();
        validador.Setup(v => v.ValidarFormato(It.IsAny<string>())).Returns(true);
        var cliente = new Mock<IServicioClienteUsuarios>();
        cliente.Setup(c => c.ObtenerPorCorreoAsync(CorreoPrueba, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        var estadoOAuth = new Mock<IServicioEstadoOAuth>();
        estadoOAuth.Setup(e => e.GenerarParametrosOAuth())
            .Returns((StatePrueba, NoncePrueba, CodeVerifierPrueba, CodeChallengePrueba));
        SesionOAuth? sesionCapturada = null;
        estadoOAuth.Setup(e => e.GuardarSesionAsync(It.IsAny<SesionOAuth>(), It.IsAny<CancellationToken>()))
            .Callback<SesionOAuth, CancellationToken>((s, _) => sesionCapturada = s)
            .Returns(Task.CompletedTask);
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        proveedor.Setup(p => p.ObtenerConfiguracionInternaAsync())
            .ReturnsAsync(new ConfiguracionOAuthInterno(
                "tenant", "cid", "sec", RedirectInterno, "https://token", "https://userinfo"));
        var construitor = new Mock<IConstruitorUrlOAuthServicio>();
        construitor.Setup(c => c.ConstruirUrl(1, StatePrueba, NoncePrueba, CodeChallengePrueba, CorreoPrueba))
            .Returns(UrlOAuthPrueba);
        proveedor.Setup(p => p.ObtenerConfiguracionExternaAsync())
            .ThrowsAsync(new InvalidOperationException("No debe llamarse para usuario interno"));

        var casoDeUso = CrearCasoDeUso(
            validador.Object,
            cliente.Object,
            estadoOAuth.Object,
            construitor.Object,
            proveedor.Object);

        var respuesta = await casoDeUso.EjecutarAsync(new ValidarCorreoSolicitud(CorreoPrueba));

        Assert.Equal(UrlOAuthPrueba, respuesta.UrlAutenticacion);
        Assert.Equal("INTERNO", respuesta.Tipo);
        Assert.Equal(CorreoPrueba, respuesta.Correo);
        Assert.Equal(600, respuesta.ExpiraEn);
        Assert.NotNull(sesionCapturada);
        Assert.Equal(StatePrueba, sesionCapturada!.State);
        Assert.Equal(idUsuario, sesionCapturada.IdUsuario);
        Assert.Equal(1, sesionCapturada.Tipo);
        Assert.Equal(idCompania, sesionCapturada.IdCompania);
        Assert.Equal(RedirectInterno, sesionCapturada.RedirectUri);
        Assert.Equal(CodeVerifierPrueba, sesionCapturada.CodeVerifier);
        Assert.Equal(CorreoPrueba, sesionCapturada.Correo);
        construitor.Verify(c => c.ConstruirUrl(1, StatePrueba, NoncePrueba, CodeChallengePrueba, CorreoPrueba), Times.Once);
        proveedor.Verify(p => p.ObtenerConfiguracionInternaAsync(), Times.Once);
        proveedor.Verify(p => p.ObtenerConfiguracionExternaAsync(), Times.Never);
    }

    /// <summary>
    /// Usuario externo activo: usa configuración externa y tipo numérico 2 en la URL.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioExternoActivo_DebeUsarConfiguracionExterna()
    {
        var idUsuario = Guid.NewGuid();
        var usuario = CrearUsuarioDto(idUsuario, CorreoPrueba, tipoUsuario: "EXTERNO");
        var validador = new Mock<IValidadorCorreoServicio>();
        validador.Setup(v => v.ValidarFormato(It.IsAny<string>())).Returns(true);
        var cliente = new Mock<IServicioClienteUsuarios>();
        cliente.Setup(c => c.ObtenerPorCorreoAsync(CorreoPrueba, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        var estadoOAuth = new Mock<IServicioEstadoOAuth>();
        estadoOAuth.Setup(e => e.GenerarParametrosOAuth())
            .Returns((StatePrueba, NoncePrueba, CodeVerifierPrueba, CodeChallengePrueba));
        estadoOAuth.Setup(e => e.GuardarSesionAsync(It.IsAny<SesionOAuth>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        proveedor.Setup(p => p.ObtenerConfiguracionExternaAsync())
            .ReturnsAsync(new ConfiguracionOAuthExterno(
                "name", "tid", "pol", "cid", "sec", RedirectExterno, "https://token", "https://userinfo"));
        proveedor.Setup(p => p.ObtenerConfiguracionInternaAsync())
            .ThrowsAsync(new InvalidOperationException("No debe llamarse para usuario externo"));
        var construitor = new Mock<IConstruitorUrlOAuthServicio>();
        construitor.Setup(c => c.ConstruirUrl(2, StatePrueba, NoncePrueba, CodeChallengePrueba, CorreoPrueba))
            .Returns(UrlOAuthPrueba);

        var casoDeUso = CrearCasoDeUso(
            validador.Object,
            cliente.Object,
            estadoOAuth.Object,
            construitor.Object,
            proveedor.Object);

        var respuesta = await casoDeUso.EjecutarAsync(new ValidarCorreoSolicitud(CorreoPrueba));

        Assert.Equal("EXTERNO", respuesta.Tipo);
        construitor.Verify(c => c.ConstruirUrl(2, StatePrueba, NoncePrueba, CodeChallengePrueba, CorreoPrueba), Times.Once);
        proveedor.Verify(p => p.ObtenerConfiguracionExternaAsync(), Times.Once);
        proveedor.Verify(p => p.ObtenerConfiguracionInternaAsync(), Times.Never);
    }

    /// <summary>
    /// Debe recortar espacios al buscar usuario y al pasar login hint, pero la respuesta conserva el correo de la solicitud.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CorreoConEspacios_DebeBuscarTrimYDevolverCorreoOriginalEnRespuesta()
    {
        var correoConEspacios = $"  {CorreoPrueba}  ";
        var validador = new Mock<IValidadorCorreoServicio>();
        validador.Setup(v => v.ValidarFormato(correoConEspacios)).Returns(true);
        var cliente = new Mock<IServicioClienteUsuarios>();
        cliente.Setup(c => c.ObtenerPorCorreoAsync(CorreoPrueba, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearUsuarioDto(Guid.NewGuid(), CorreoPrueba));
        var estadoOAuth = new Mock<IServicioEstadoOAuth>();
        estadoOAuth.Setup(e => e.GenerarParametrosOAuth())
            .Returns((StatePrueba, NoncePrueba, CodeVerifierPrueba, CodeChallengePrueba));
        estadoOAuth.Setup(e => e.GuardarSesionAsync(It.IsAny<SesionOAuth>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        proveedor.Setup(p => p.ObtenerConfiguracionInternaAsync())
            .ReturnsAsync(new ConfiguracionOAuthInterno(
                "t", "c", "s", RedirectInterno, "tok", "ui"));
        var construitor = new Mock<IConstruitorUrlOAuthServicio>();
        construitor.Setup(c => c.ConstruirUrl(1, StatePrueba, NoncePrueba, CodeChallengePrueba, CorreoPrueba))
            .Returns(UrlOAuthPrueba);

        var casoDeUso = CrearCasoDeUso(
            validador.Object,
            cliente.Object,
            estadoOAuth.Object,
            construitor.Object,
            proveedor.Object);

        var respuesta = await casoDeUso.EjecutarAsync(new ValidarCorreoSolicitud(correoConEspacios));

        Assert.Equal(correoConEspacios, respuesta.Correo);
        cliente.Verify(c => c.ObtenerPorCorreoAsync(CorreoPrueba, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static ValidarCorreoCasoDeUso CrearCasoDeUso(
        IValidadorCorreoServicio validadorCorreo,
        IServicioClienteUsuarios? servicioClienteUsuarios = null,
        IServicioEstadoOAuth? servicioEstadoOAuth = null,
        IConstruitorUrlOAuthServicio? construitorUrlOAuth = null,
        IProveedorConfiguracionOAuth? proveedorConfig = null)
    {
        var validador = new Mock<IValidadorCorreoServicio>();
        validador.Setup(v => v.ValidarFormato(It.IsAny<string>())).Returns(true);
        var cliente = new Mock<IServicioClienteUsuarios>();
        cliente.Setup(c => c.ObtenerPorCorreoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearUsuarioDto(Guid.NewGuid(), CorreoPrueba));
        var estado = new Mock<IServicioEstadoOAuth>();
        estado.Setup(e => e.GenerarParametrosOAuth())
            .Returns((StatePrueba, NoncePrueba, CodeVerifierPrueba, CodeChallengePrueba));
        estado.Setup(e => e.GuardarSesionAsync(It.IsAny<SesionOAuth>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var construitor = new Mock<IConstruitorUrlOAuthServicio>();
        construitor.Setup(c => c.ConstruirUrl(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .Returns(UrlOAuthPrueba);
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        proveedor.Setup(p => p.ObtenerConfiguracionInternaAsync())
            .ReturnsAsync(new ConfiguracionOAuthInterno("t", "c", "s", RedirectInterno, "tok", "ui"));
        proveedor.Setup(p => p.ObtenerConfiguracionExternaAsync())
            .ReturnsAsync(new ConfiguracionOAuthExterno("n", "t", "p", "c", "s", RedirectExterno, "tok", "ui"));

        return new ValidarCorreoCasoDeUso(
            validadorCorreo,
            servicioClienteUsuarios ?? cliente.Object,
            servicioEstadoOAuth ?? estado.Object,
            construitorUrlOAuth ?? construitor.Object,
            proveedorConfig ?? proveedor.Object);
    }

    private static UsuarioDto CrearUsuarioDto(
        Guid idUsuario,
        string correo,
        bool activo = true,
        string tipoUsuario = "INTERNO",
        Guid? idCompania = null)
    {
        return new UsuarioDto(
            idUsuario,
            correo,
            "Nombre",
            "Apellido",
            "Nombre Apellido",
            tipoUsuario,
            idCompania,
            activo,
            null);
    }
}
