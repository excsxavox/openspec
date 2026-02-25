using Moq;
using Microsoft.Extensions.Hosting;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Servicios;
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
    public void Constructor_ConLectorNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConfiguracionNuevaVentaServicio(mockLogger.Object, null!));

        Assert.Equal("lector", ex.ParamName);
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
