using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Catalogos.Api.PuntosFinales.Salud.v1;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Api.PruebasUnitarias.PuntosFinales.Salud.v1;

/// <summary>
/// Pruebas unitarias para <see cref="SaludLivenessControlador"/>.
/// </summary>
public class SaludLivenessControladorPruebasUnitarias
{
    /// <summary>
    /// Rechaza logger nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new SaludLivenessControlador(null!, Mock.Of<IProveedorIdTrace>()));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    /// <summary>
    /// Liveness devuelve 200 y cuerpo con estado saludable.
    /// </summary>
    [Fact]
    public void VerificarSalud_DeberiaRetornarOk()
    {
        var mockTrace = new Mock<IProveedorIdTrace>(MockBehavior.Strict);
        mockTrace.Setup(t => t.ObtenerRutaActual()).Returns("/api/salud/v1");

        var mockLogger = new Mock<ILoggerPort>(MockBehavior.Loose);
        var controlador = new SaludLivenessControlador(mockLogger.Object, mockTrace.Object);

        var resultado = controlador.VerificarSalud();

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var estado = ok.Value!.GetType().GetProperty("estado", BindingFlags.Public | BindingFlags.Instance)
            ?.GetValue(ok.Value) as string;
        Assert.Equal("saludable", estado);
    }
}
