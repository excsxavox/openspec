using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarVentasCompletasOrquestadoCasoDeUso.
/// </summary>
public class ConsultarVentasCompletasOrquestadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServiceScopeFactory> _mockScopeFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IConfiguration> _mockConfiguration;

    public ConsultarVentasCompletasOrquestadoCasoDeUsoPruebasUnitarias()
    {
        _mockScopeFactory = new Mock<IServiceScopeFactory>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockConfiguration = new Mock<IConfiguration>();
    }

    [Fact]
    public void Constructor_ConScopeFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasOrquestadoCasoDeUso(
                null!,
                _mockLogger.Object,
                _mockServicioCatalogos.Object,
                _mockConfiguration.Object));
        Assert.Equal("scopeFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasOrquestadoCasoDeUso(
                _mockScopeFactory.Object,
                null!,
                _mockServicioCatalogos.Object,
                _mockConfiguration.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasOrquestadoCasoDeUso(
                _mockScopeFactory.Object,
                _mockLogger.Object,
                null!,
                _mockConfiguration.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasOrquestadoCasoDeUso(
                _mockScopeFactory.Object,
                _mockLogger.Object,
                _mockServicioCatalogos.Object,
                null!));
        Assert.Equal("configuration", ex.ParamName);
    }
}
