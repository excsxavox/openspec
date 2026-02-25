using Microsoft.Extensions.Hosting;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ConfiguracionNuevaVentaServicio"/>.
/// </summary>
public class ConfiguracionNuevaVentaServicioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockHostEnv = new Mock<IHostEnvironment>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConfiguracionNuevaVentaServicio(null!, mockHostEnv.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockHostEnv = new Mock<IHostEnvironment>();
        mockHostEnv.Setup(h => h.ContentRootPath).Returns(Path.GetTempPath());

        var servicio = new ConfiguracionNuevaVentaServicio(mockLogger.Object, mockHostEnv.Object);

        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task ObtenerConfigFormularioAsync_ConTipoInvalido_DeberiaLanzarArgumentException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockHostEnv = new Mock<IHostEnvironment>();
        mockHostEnv.Setup(h => h.ContentRootPath).Returns(Path.GetTempPath());

        var servicio = new ConfiguracionNuevaVentaServicio(mockLogger.Object, mockHostEnv.Object);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            servicio.ObtenerConfigFormularioAsync("tipoInvalido", "NATURAL", null));

        Assert.Equal("tipo", ex.ParamName);
        Assert.Contains("tipoInvalido", ex.Message);
    }
}
