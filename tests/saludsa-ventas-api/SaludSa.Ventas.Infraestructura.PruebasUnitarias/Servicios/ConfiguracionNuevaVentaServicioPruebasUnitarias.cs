using Moq;
using Microsoft.Extensions.Hosting;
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
        var hostEnvironment = new Mock<IHostEnvironment>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConfiguracionNuevaVentaServicio(null!, hostEnvironment));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarse()
    {
        var logger = new Mock<ILoggerPort>().Object;
        var hostEnvironment = new Mock<IHostEnvironment>();
        hostEnvironment.Setup(x => x.ContentRootPath).Returns(AppContext.BaseDirectory);

        var servicio = new ConfiguracionNuevaVentaServicio(logger, hostEnvironment.Object);

        Assert.NotNull(servicio);
    }
}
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
