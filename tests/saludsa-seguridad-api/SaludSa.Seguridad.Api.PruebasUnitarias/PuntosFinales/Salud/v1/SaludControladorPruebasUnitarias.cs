using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Seguridad.Api.PuntosFinales.Salud.v1;

namespace SaludSa.Seguridad.Api.PruebasUnitarias.PuntosFinales.Salud.v1;

/// <summary>
/// Pruebas unitarias para <see cref="SaludControlador"/>.
/// </summary>
public class SaludControladorPruebasUnitarias
{
    /// <summary>
    /// Health check devuelve 200 y cuerpo con estado esperado; notifica al logger de eventos.
    /// </summary>
    [Fact]
    public void VerificarSalud_DeberiaRetornarOkYRegistrarEvento()
    {
        var mockLoggerPort = new Mock<ILoggerPort>(MockBehavior.Strict);
        mockLoggerPort
            .Setup(l => l.Info(
                "Health check ejecutado",
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("Servicio") && d.ContainsKey("Endpoint"))));

        var controlador = new SaludControlador(
            NullLogger<SaludControlador>.Instance,
            mockLoggerPort.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        controlador.HttpContext.Request.Path = "/api/seguridad/v1/salud";

        var resultado = controlador.VerificarSalud();

        var ok = Assert.IsType<OkObjectResult>(resultado);
        dynamic cuerpo = ok.Value!;
        Assert.Equal("saludable", (string)cuerpo.estado);
        Assert.Equal("API Seguridad SaludSa funcionando correctamente", (string)cuerpo.mensaje);
        mockLoggerPort.Verify(
            l => l.Info(
                "Health check ejecutado",
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
