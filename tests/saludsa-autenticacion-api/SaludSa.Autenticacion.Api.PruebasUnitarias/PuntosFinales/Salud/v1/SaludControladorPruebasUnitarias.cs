using System.Reflection;
using Autenticacion.Api.PuntosFinales.Salud.v1;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Api.PruebasUnitarias.PuntosFinales.Salud.v1;

/// <summary>
/// Pruebas unitarias para <see cref="SaludControlador"/>.
/// </summary>
public class SaludControladorPruebasUnitarias
{
    /// <summary>
    /// El endpoint de salud debe responder 200 y registrar el evento en el puerto de logging.
    /// </summary>
    [Fact]
    public void VerificarSalud_DeberiaRetornarOkYRegistrarEvento()
    {
        var mockLoggerPort = new Mock<ILoggerPort>(MockBehavior.Loose);
        var controlador = new SaludControlador(NullLogger<SaludControlador>.Instance, mockLoggerPort.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        controlador.HttpContext.Request.Path = "/api/autenticacion/v1/salud";

        var resultado = controlador.VerificarSalud();

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var mensaje = ok.Value!.GetType().GetProperty("mensaje", BindingFlags.Public | BindingFlags.Instance)
            ?.GetValue(ok.Value) as string;
        Assert.Contains("Autenticación", mensaje, StringComparison.OrdinalIgnoreCase);
        mockLoggerPort.Verify(
            l => l.Info("Health check ejecutado", It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
