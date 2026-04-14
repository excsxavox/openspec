using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Autenticacion.Api.PuntosFinales.Autenticacion.v1;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Api.PruebasUnitarias.PuntosFinales.Autenticacion.v1;

/// <summary>
/// Pruebas unitarias para <see cref="AutenticacionControlador"/>.
/// </summary>
public class AutenticacionControladorPruebasUnitarias
{
    private static AutenticacionControlador CrearSoloParaHealth(ILoggerPort loggerPort) =>
        new(
            null!,
            null!,
            null!,
            null!,
            NullLogger<AutenticacionControlador>.Instance,
            loggerPort);

    private static AutenticacionControlador CrearConValidarCorreo(
        ValidarCorreoCasoDeUso validarCorreo,
        ILoggerPort loggerPort) =>
        new(
            validarCorreo,
            null!,
            null!,
            null!,
            NullLogger<AutenticacionControlador>.Instance,
            loggerPort);

    private static void AsignarHttpContext(AutenticacionControlador controlador)
    {
        controlador.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
    }

    /// <summary>
    /// Health del controlador de autenticación devuelve 200 con datos en <see cref="RespuestaApi{T}"/>.
    /// </summary>
    [Fact]
    public void Health_DeberiaRetornarOkConEstadoOperativo()
    {
        var controlador = CrearSoloParaHealth(new Mock<ILoggerPort>(MockBehavior.Loose).Object);
        AsignarHttpContext(controlador);

        var resultado = controlador.Health();

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var envoltorio = ok.Value!;
        var tipoEnv = envoltorio.GetType();
        var resultadoOperacion = tipoEnv.GetProperty("Resultado", BindingFlags.Public | BindingFlags.Instance)
            ?.GetValue(envoltorio);
        Assert.NotNull(resultadoOperacion);
        var codigo = (int)resultadoOperacion!.GetType().GetProperty("Codigo")!.GetValue(resultadoOperacion)!;
        Assert.Equal(200, codigo);
        var data = tipoEnv.GetProperty("Data", BindingFlags.Public | BindingFlags.Instance)?.GetValue(envoltorio);
        Assert.NotNull(data);
        var estado = data!.GetType().GetProperty("estado", BindingFlags.Public | BindingFlags.Instance)
            ?.GetValue(data) as string;
        Assert.Equal("operativo", estado);
    }

    /// <summary>
    /// Usuario inexistente debe mapearse a 404 estándar.
    /// </summary>
    [Fact]
    public async Task ValidarCorreo_UsuarioNoEncontrado_DeberiaRetornarNotFound()
    {
        var mockValidador = new Mock<IValidadorCorreoServicio>(MockBehavior.Strict);
        mockValidador.Setup(v => v.ValidarFormato("x@test.com")).Returns(true);
        var mockUsuarios = new Mock<IServicioClienteUsuarios>(MockBehavior.Strict);
        mockUsuarios
            .Setup(u => u.ObtenerPorCorreoAsync("x@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioDto?)null);

        var casoDeUso = new ValidarCorreoCasoDeUso(
            mockValidador.Object,
            mockUsuarios.Object,
            Mock.Of<IServicioEstadoOAuth>(),
            Mock.Of<IConstruitorUrlOAuthServicio>(),
            Mock.Of<IProveedorConfiguracionOAuth>());

        var controlador = CrearConValidarCorreo(casoDeUso, new Mock<ILoggerPort>(MockBehavior.Loose).Object);
        AsignarHttpContext(controlador);

        var resultado = await controlador.ValidarCorreo(
            new ValidarCorreoSolicitud("x@test.com"),
            CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    /// <summary>
    /// Formato de correo inválido debe mapearse a 400.
    /// </summary>
    [Fact]
    public async Task ValidarCorreo_FormatoInvalido_DeberiaRetornarBadRequest()
    {
        var mockValidador = new Mock<IValidadorCorreoServicio>(MockBehavior.Strict);
        mockValidador.Setup(v => v.ValidarFormato("no-es-correo")).Returns(false);

        var casoDeUso = new ValidarCorreoCasoDeUso(
            mockValidador.Object,
            Mock.Of<IServicioClienteUsuarios>(),
            Mock.Of<IServicioEstadoOAuth>(),
            Mock.Of<IConstruitorUrlOAuthServicio>(),
            Mock.Of<IProveedorConfiguracionOAuth>());

        var controlador = CrearConValidarCorreo(casoDeUso, new Mock<ILoggerPort>(MockBehavior.Loose).Object);
        AsignarHttpContext(controlador);

        var resultado = await controlador.ValidarCorreo(
            new ValidarCorreoSolicitud("no-es-correo"),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    /// <summary>
    /// Flujo feliz de validación de correo devuelve URL OAuth en la respuesta estándar.
    /// </summary>
    [Fact]
    public async Task ValidarCorreo_ConUsuarioInterno_DeberiaRetornarOkConUrl()
    {
        const string correo = "interno@test.com";
        var usuario = new UsuarioDto(
            Guid.NewGuid(),
            correo,
            "N",
            "A",
            null,
            "INTERNO",
            Guid.NewGuid(),
            true,
            null);

        var mockValidador = new Mock<IValidadorCorreoServicio>(MockBehavior.Strict);
        mockValidador.Setup(v => v.ValidarFormato(correo)).Returns(true);

        var mockUsuarios = new Mock<IServicioClienteUsuarios>(MockBehavior.Strict);
        mockUsuarios
            .Setup(u => u.ObtenerPorCorreoAsync(correo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        var mockEstado = new Mock<IServicioEstadoOAuth>(MockBehavior.Strict);
        mockEstado.Setup(s => s.GenerarParametrosOAuth()).Returns(("st", "no", "cv", "cc"));
        mockEstado
            .Setup(s => s.GuardarSesionAsync(It.IsAny<SesionOAuth>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var mockProveedor = new Mock<IProveedorConfiguracionOAuth>(MockBehavior.Strict);
        mockProveedor
            .Setup(p => p.ObtenerConfiguracionInternaAsync())
            .ReturnsAsync(new ConfiguracionOAuthInterno("tid", "cid", "sec", "https://cb", "te", "ui"));

        const string urlEsperada = "https://login.microsoft.fake/authorize";
        var mockConstruir = new Mock<IConstruitorUrlOAuthServicio>(MockBehavior.Strict);
        mockConstruir
            .Setup(c => c.ConstruirUrl(1, "st", "no", "cc", correo))
            .Returns(urlEsperada);

        var casoDeUso = new ValidarCorreoCasoDeUso(
            mockValidador.Object,
            mockUsuarios.Object,
            mockEstado.Object,
            mockConstruir.Object,
            mockProveedor.Object);

        var controlador = CrearConValidarCorreo(casoDeUso, new Mock<ILoggerPort>(MockBehavior.Loose).Object);
        AsignarHttpContext(controlador);

        var resultado = await controlador.ValidarCorreo(new ValidarCorreoSolicitud(correo), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var envoltorio = Assert.IsType<RespuestaApi<ValidarCorreoRespuesta>>(ok.Value);
        Assert.NotNull(envoltorio.Data);
        Assert.Equal(urlEsperada, envoltorio.Data!.UrlAutenticacion);
    }
}
