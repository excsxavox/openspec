using Moq;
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
        var mockLector = new Mock<ILectorContenidoConfiguracion>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConfiguracionNuevaVentaServicio(null!, mockLector.Object));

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
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockLector = new Mock<ILectorContenidoConfiguracion>();

        var servicio = new ConfiguracionNuevaVentaServicio(mockLogger.Object, mockLector.Object);

        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task ObtenerConfigFormularioAsync_ConTipoInvalido_DeberiaLanzarArgumentException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockLector = new Mock<ILectorContenidoConfiguracion>();

        var servicio = new ConfiguracionNuevaVentaServicio(mockLogger.Object, mockLector.Object);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            servicio.ObtenerConfigFormularioAsync("tipoInvalido", "NATURAL", null));

        Assert.Equal("tipo", ex.ParamName);
        Assert.Contains("tipoInvalido", ex.Message);
    }
}
