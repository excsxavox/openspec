using Microsoft.AspNetCore.Mvc;
using Usuarios.Api.PuntosFinales.Salud.v1;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Salud.v1;

/// <summary>
/// Pruebas unitarias para SaludControlador (health check).
/// </summary>
public class SaludControladorPruebasUnitarias
{
    [Fact]
    public void VerificarSalud_DeberiaRetornarOkConMensaje()
    {
        var controlador = new SaludControlador();

        var resultado = controlador.VerificarSalud();

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);
        var valor = okResult.Value;
        var propiedad = valor?.GetType().GetProperty("mensaje");
        Assert.NotNull(propiedad);
        var mensaje = propiedad.GetValue(valor) as string;
        Assert.Equal("Servicio de Usuarios funcionando correctamente", mensaje);
    }
}
