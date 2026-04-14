using System.Net.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Pruebas unitarias para <see cref="IntercambiarTokenMicrosoftHandler"/>.
/// </summary>
public class IntercambiarTokenMicrosoftHandlerPruebasUnitarias
{
    /// <summary>
    /// Con errores previos no debe llamar al servicio de intercambio.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConErroresPrevios_NoDebeLlamarIntercambio()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.AgregarError("error previo");
        contexto.SesionOAuth = CallbackPipelinePruebaAyudante.CrearSesionOAuth("u@test.com");
        var intercambio = new Mock<IServicioIntercambioToken>();
        var handler = new IntercambiarTokenMicrosoftHandler(intercambio.Object, NullLogger<IntercambiarTokenMicrosoftHandler>.Instance);

        await handler.ManejarAsync(contexto);

        intercambio.Verify(
            i => i.IntercambiarCodigoPorTokenAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<string?>()),
            Times.Never);
    }

    /// <summary>
    /// Sin sesión OAuth no debe intercambiar código.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinSesionOAuth_NoDebeIntercambiar()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        var intercambio = new Mock<IServicioIntercambioToken>();
        var handler = new IntercambiarTokenMicrosoftHandler(intercambio.Object, NullLogger<IntercambiarTokenMicrosoftHandler>.Instance);

        await handler.ManejarAsync(contexto);

        intercambio.Verify(
            i => i.IntercambiarCodigoPorTokenAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<string?>()),
            Times.Never);
    }

    /// <summary>
    /// Usuario interno: usa Graph vía <see cref="IServicioIntercambioToken.ObtenerInfoUsuarioAsync"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioInterno_DebeObtenerInfoPorGraph()
    {
        var sesion = CallbackPipelinePruebaAyudante.CrearSesionOAuth("interno@test.com", tipo: 1);
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.SesionOAuth = sesion;
        var tokenMs = new TokenMicrosoftRespuesta("access-ms", "Bearer", 3600, null, null);
        var infoMs = new InfoUsuarioMicrosoftRespuesta("interno@test.com", "Nombre", "oid-1");
        var intercambio = new Mock<IServicioIntercambioToken>();
        intercambio.Setup(i => i.IntercambiarCodigoPorTokenAsync(
                contexto.Solicitud.Code,
                true,
                sesion.RedirectUri,
                sesion.CodeVerifier))
            .ReturnsAsync(tokenMs);
        intercambio.Setup(i => i.ObtenerInfoUsuarioAsync("access-ms", true))
            .ReturnsAsync(infoMs);
        var handler = new IntercambiarTokenMicrosoftHandler(intercambio.Object, NullLogger<IntercambiarTokenMicrosoftHandler>.Instance);

        await handler.ManejarAsync(contexto);

        Assert.Empty(contexto.Errores);
        Assert.Same(tokenMs, contexto.TokenMicrosoft);
        Assert.Same(infoMs, contexto.InfoUsuarioMicrosoft);
        intercambio.Verify(i => i.ObtenerInfoUsuarioAsync("access-ms", true), Times.Once);
    }

    /// <summary>
    /// Usuario externo con ID token: decodifica claims sin llamar a Graph.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioExternoConIdToken_DebeDecodificarJwt()
    {
        // JWT legible sin validar firma: header {"alg":"none","typ":"JWT"}, payload {"email":"externo@test.com","sub":"sub-ext"}
        const string idToken =
            "eyJhbGciOiJub25lIiwidHlwIjoiSldUIn0.eyJlbWFpbCI6ImV4dGVybm9AdGVzdC5jb20iLCJzdWIiOiJzdWItZXh0In0.";
        var sesion = CallbackPipelinePruebaAyudante.CrearSesionOAuth("externo@test.com", tipo: 2);
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.SesionOAuth = sesion;
        var tokenMs = new TokenMicrosoftRespuesta("access-b2c", "Bearer", 3600, null, idToken);
        var intercambio = new Mock<IServicioIntercambioToken>();
        intercambio.Setup(i => i.IntercambiarCodigoPorTokenAsync(
                It.IsAny<string>(),
                false,
                It.IsAny<string>(),
                It.IsAny<string?>()))
            .ReturnsAsync(tokenMs);
        var handler = new IntercambiarTokenMicrosoftHandler(intercambio.Object, NullLogger<IntercambiarTokenMicrosoftHandler>.Instance);

        await handler.ManejarAsync(contexto);

        Assert.Empty(contexto.Errores);
        Assert.NotNull(contexto.InfoUsuarioMicrosoft);
        Assert.Equal("externo@test.com", contexto.InfoUsuarioMicrosoft!.Correo);
        Assert.Equal("sub-ext", contexto.InfoUsuarioMicrosoft.IdExterno);
        intercambio.Verify(i => i.ObtenerInfoUsuarioAsync(It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
    }

    /// <summary>
    /// Fallo al intercambiar debe agregar error al contexto.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ErrorAlIntercambiar_DebeAgregarError()
    {
        var sesion = CallbackPipelinePruebaAyudante.CrearSesionOAuth("x@test.com");
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.SesionOAuth = sesion;
        var intercambio = new Mock<IServicioIntercambioToken>();
        intercambio.Setup(i => i.IntercambiarCodigoPorTokenAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<string?>()))
            .ThrowsAsync(new HttpRequestException("timeout"));
        var handler = new IntercambiarTokenMicrosoftHandler(intercambio.Object, NullLogger<IntercambiarTokenMicrosoftHandler>.Instance);

        await handler.ManejarAsync(contexto);

        Assert.Contains(contexto.Errores, e => e.Contains("Microsoft", StringComparison.Ordinal));
    }
}
