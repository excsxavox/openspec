using Microsoft.AspNetCore.Mvc;
using SaludSa.ConexionExterna.Api.PuntosFinales.Salud.v1;

namespace SaludSa.ConexionExterna.Api.PruebasUnitarias.PuntosFinales.Salud.v1;

/// <summary>
/// Pruebas unitarias para <see cref="SaludControlador"/>.
/// </summary>
public class SaludControladorPruebasUnitarias
{
    private readonly SaludControlador _controlador;

    public SaludControladorPruebasUnitarias()
    {
        _controlador = new SaludControlador();
    }

    [Fact]
    public void VerificarSalud_DeberiaRetornarOkConRespuestaCorrecta()
    {
        // Act
        var resultado = _controlador.VerificarSalud();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = okResult.Value;
        Assert.NotNull(respuesta);

        Assert.Equal("Saludable", ObtenerPropiedad<string>(respuesta!, "Estado"));
        Assert.Equal("SaludSa.ConexionExterna.Api", ObtenerPropiedad<string>(respuesta!, "Servicio"));
        Assert.Contains("funcionando correctamente", ObtenerPropiedad<string>(respuesta!, "Mensaje"));
        Assert.Equal("1.0.0", ObtenerPropiedad<string>(respuesta!, "Version"));
        var timestamp = ObtenerPropiedad<DateTime>(respuesta!, "Timestamp");
        Assert.True(timestamp <= DateTime.UtcNow);
        Assert.True(timestamp >= DateTime.UtcNow.AddSeconds(-1));
    }

    [Fact]
    public void VerificarSalud_DeberiaRetornarRespuestaConTimestampReciente()
    {
        // Arrange
        var antes = DateTime.UtcNow;

        // Act
        var resultado = _controlador.VerificarSalud();
        var despues = DateTime.UtcNow;

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = okResult.Value;
        Assert.NotNull(respuesta);
        var timestamp = ObtenerPropiedad<DateTime>(respuesta!, "Timestamp");

        Assert.True(timestamp >= antes.AddSeconds(-1));
        Assert.True(timestamp <= despues.AddSeconds(1));
    }

    [Fact]
    public void VerificarSalud_MultiplesLlamadas_DeberiaRetornarRespuestasConsistentes()
    {
        // Act
        var resultado1 = _controlador.VerificarSalud();
        var resultado2 = _controlador.VerificarSalud();

        // Assert
        var okResult1 = Assert.IsType<OkObjectResult>(resultado1);
        var okResult2 = Assert.IsType<OkObjectResult>(resultado2);
        var respuesta1 = okResult1.Value;
        var respuesta2 = okResult2.Value;
        Assert.NotNull(respuesta1);
        Assert.NotNull(respuesta2);

        Assert.Equal(
            ObtenerPropiedad<string>(respuesta1!, "Estado"),
            ObtenerPropiedad<string>(respuesta2!, "Estado"));
        Assert.Equal(
            ObtenerPropiedad<string>(respuesta1!, "Servicio"),
            ObtenerPropiedad<string>(respuesta2!, "Servicio"));
        Assert.Equal(
            ObtenerPropiedad<string>(respuesta1!, "Mensaje"),
            ObtenerPropiedad<string>(respuesta2!, "Mensaje"));
        Assert.Equal(
            ObtenerPropiedad<string>(respuesta1!, "Version"),
            ObtenerPropiedad<string>(respuesta2!, "Version"));
    }

    private static T ObtenerPropiedad<T>(object instancia, string nombrePropiedad)
    {
        var propiedad = instancia.GetType().GetProperty(nombrePropiedad);
        Assert.NotNull(propiedad);

        var valor = propiedad.GetValue(instancia);
        return Assert.IsType<T>(valor);
    }
}
