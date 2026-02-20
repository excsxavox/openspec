using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Api.PuntosFinales.Salud.v1;

namespace SaludSa.Perfil.Api.PruebasUnitarias.PuntosFinales.Salud.v1;

/// <summary>
/// Pruebas unitarias para <see cref="SaludControlador"/>.
/// </summary>
public class SaludControladorPruebasUnitarias
{
    [Fact]
    public void VerificarSalud_DeberiaRetornarOkConObjetoEstado()
    {
        var logger = new Mock<ILoggerPort>();
        var controlador = new SaludControlador(logger.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        var resultado = controlador.VerificarSalud();

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
    }
}
