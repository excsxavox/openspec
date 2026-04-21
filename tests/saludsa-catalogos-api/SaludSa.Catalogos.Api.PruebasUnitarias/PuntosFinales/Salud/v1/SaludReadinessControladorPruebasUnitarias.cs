using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Catalogos.Api.PuntosFinales.Salud.v1;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Api.PruebasUnitarias.PuntosFinales.Salud.v1;

/// <summary>
/// Pruebas unitarias para <see cref="SaludReadinessControlador"/>.
/// </summary>
public class SaludReadinessControladorPruebasUnitarias
{
    /// <summary>
    /// Cuando la precarga está lista, responde 200.
    /// </summary>
    [Fact]
    public async Task VerificarReadiness_ConPrecargaLista_DeberiaRetornarOk()
    {
        var fecha = DateTime.UtcNow;
        var mockPrecarga = new Mock<IServicioEstadoPrecarga>(MockBehavior.Strict);
        mockPrecarga
            .Setup(p => p.ObtenerEstadoParaReadinessAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, fecha));

        var controlador = new SaludReadinessControlador(
            new Mock<ILoggerPort>(MockBehavior.Loose).Object,
            mockPrecarga.Object);

        var resultado = await controlador.VerificarReadiness(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var listo = ok.Value!.GetType().GetProperty("listo", BindingFlags.Public | BindingFlags.Instance)
            ?.GetValue(ok.Value);
        Assert.True(Assert.IsType<bool>(listo));
    }

    /// <summary>
    /// Cuando la precarga no está lista, responde 503.
    /// </summary>
    [Fact]
    public async Task VerificarReadiness_ConPrecargaPendiente_DeberiaRetornar503()
    {
        var mockPrecarga = new Mock<IServicioEstadoPrecarga>(MockBehavior.Strict);
        mockPrecarga
            .Setup(p => p.ObtenerEstadoParaReadinessAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, (DateTime?)null));

        var controlador = new SaludReadinessControlador(
            new Mock<ILoggerPort>(MockBehavior.Loose).Object,
            mockPrecarga.Object);

        var resultado = await controlador.VerificarReadiness(CancellationToken.None);

        var obj = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(503, obj.StatusCode);
    }
}
