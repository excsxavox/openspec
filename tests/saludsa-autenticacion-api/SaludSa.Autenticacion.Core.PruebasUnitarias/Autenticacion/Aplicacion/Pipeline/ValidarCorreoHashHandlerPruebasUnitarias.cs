using System.Reflection;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Pruebas unitarias para <see cref="ValidarCorreoHashHandler"/>.
/// </summary>
public class ValidarCorreoHashHandlerPruebasUnitarias
{
    /// <summary>
    /// Con errores previos no debe validar ni agregar errores nuevos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConErroresPrevios_NoDebeModificarErrores()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.AgregarError("previo");
        contexto.SesionOAuth = CallbackPipelinePruebaAyudante.CrearSesionOAuth("a@test.com");
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("a@test.com", null, null);
        var logger = new Mock<ILoggerPort>();
        var handler = new ValidarCorreoHashHandler(logger.Object);

        await handler.ManejarAsync(contexto);

        Assert.Single(contexto.Errores);
    }

    /// <summary>
    /// Correo vacío en sesión (compatibilidad) debe marcar error.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CorreoSesionVacio_DebeAgregarError()
    {
        var sesion = CallbackPipelinePruebaAyudante.CrearSesionOAuth("legacy@test.com");
        typeof(SesionOAuth).GetProperty(nameof(SesionOAuth.Correo), BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(sesion, "   ");
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.SesionOAuth = sesion;
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("x@test.com", null, null);
        var handler = new ValidarCorreoHashHandler(new Mock<ILoggerPort>().Object);

        await handler.ManejarAsync(contexto);

        Assert.Contains(contexto.Errores, e => e.Contains("Sesión", StringComparison.Ordinal));
    }

    /// <summary>
    /// Correo Microsoft distinto al de la solicitud inicial debe fallar.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CorreosDistintos_DebeAgregarError()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.SesionOAuth = CallbackPipelinePruebaAyudante.CrearSesionOAuth("inicial@test.com");
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("otro@test.com", null, null);
        var handler = new ValidarCorreoHashHandler(new Mock<ILoggerPort>().Object);

        await handler.ManejarAsync(contexto);

        Assert.Contains(contexto.Errores, e => e.Contains("no coincide", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Mismo correo (ignorando mayúsculas y espacios) no debe generar error.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CorreosCoincidentes_Normalizados_NoDebeAgregarError()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.SesionOAuth = CallbackPipelinePruebaAyudante.CrearSesionOAuth("  User@Test.COM  ");
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("user@test.com", null, null);
        var handler = new ValidarCorreoHashHandler(new Mock<ILoggerPort>().Object);

        await handler.ManejarAsync(contexto);

        Assert.Empty(contexto.Errores);
    }
}
