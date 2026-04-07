using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Pruebas unitarias para <see cref="ValidarStateHandler"/>.
/// </summary>
public class ValidarStateHandlerPruebasUnitarias
{
    private const string MensajeStateInvalido = "State inválido o expirado. Intente nuevamente.";

    /// <summary>
    /// Si Redis no devuelve sesión, debe registrar error y no asignar <see cref="CallbackContexto.SesionOAuth"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SesionAusente_DebeAgregarError()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto(state: "state-ausente");
        var oauth = new Mock<IServicioEstadoOAuth>();
        oauth.Setup(o => o.ObtenerYEliminarEstadoAsync("state-ausente", It.IsAny<CancellationToken>()))
            .ReturnsAsync((SesionOAuth?)null);
        var handler = new ValidarStateHandler(oauth.Object, NullLogger<ValidarStateHandler>.Instance);

        await handler.ManejarAsync(contexto);

        Assert.Single(contexto.Errores);
        Assert.Equal(MensajeStateInvalido, contexto.Errores[0]);
        Assert.Null(contexto.SesionOAuth);
    }

    /// <summary>
    /// Sesión válida en Redis debe asignarse al contexto sin errores.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SesionValida_DebeAsignarSesionOAuth()
    {
        var sesion = CallbackPipelinePruebaAyudante.CrearSesionOAuth("ok@test.com");
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto(state: "state-ok");
        var oauth = new Mock<IServicioEstadoOAuth>();
        oauth.Setup(o => o.ObtenerYEliminarEstadoAsync("state-ok", It.IsAny<CancellationToken>()))
            .ReturnsAsync(sesion);
        var handler = new ValidarStateHandler(oauth.Object, NullLogger<ValidarStateHandler>.Instance);

        await handler.ManejarAsync(contexto);

        Assert.Empty(contexto.Errores);
        Assert.Same(sesion, contexto.SesionOAuth);
    }

    /// <summary>
    /// Excepción del servicio debe traducirse a error de contexto controlado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ErrorEnServicio_DebeAgregarErrorGenerico()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        var oauth = new Mock<IServicioEstadoOAuth>();
        oauth.Setup(o => o.ObtenerYEliminarEstadoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("redis caído"));
        var handler = new ValidarStateHandler(oauth.Object, NullLogger<ValidarStateHandler>.Instance);

        await handler.ManejarAsync(contexto);

        Assert.Equal("Error al validar state. Intente nuevamente.", contexto.Errores.Single());
    }
}
