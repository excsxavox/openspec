using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarVentasCompletasOrquestadoCasoDeUso.
/// </summary>
public class ConsultarVentasCompletasOrquestadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ConsultarVentasCompletasCasoDeUso> _mockConsultarVentasCompletas;
    private readonly Mock<ConsultarDireccionesBienesActivasCasoDeUso> _mockConsultarDirecciones;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IHttpClientFactory> _mockHttpClientFactory;
    private readonly Mock<IConfiguration> _mockConfiguration;

    public ConsultarVentasCompletasOrquestadoCasoDeUsoPruebasUnitarias()
    {
        _mockConsultarVentasCompletas = null!;
        _mockConsultarDirecciones = null!;
        _mockLogger = new Mock<ILoggerPort>();
        _mockHttpClientFactory = new Mock<IHttpClientFactory>();
        _mockConfiguration = new Mock<IConfiguration>();
    }

    [Fact]
    public void Constructor_ConConsultarVentasCompletasNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasOrquestadoCasoDeUso(
                null!,
                null!,
                _mockLogger.Object,
                _mockHttpClientFactory.Object,
                _mockConfiguration.Object));
        Assert.Equal("consultarVentasCompletasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarDireccionesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasOrquestadoCasoDeUso(
                null!,
                null!,
                _mockLogger.Object,
                _mockHttpClientFactory.Object,
                _mockConfiguration.Object));
        Assert.Equal("consultarVentasCompletasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasOrquestadoCasoDeUso(
                null!,
                null!,
                null!,
                _mockHttpClientFactory.Object,
                _mockConfiguration.Object));
        Assert.Equal("consultarVentasCompletasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConHttpClientFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasOrquestadoCasoDeUso(
                null!,
                null!,
                _mockLogger.Object,
                null!,
                _mockConfiguration.Object));
        Assert.Equal("consultarVentasCompletasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasOrquestadoCasoDeUso(
                null!,
                null!,
                _mockLogger.Object,
                _mockHttpClientFactory.Object,
                null!));
        Assert.Equal("consultarVentasCompletasCasoDeUso", ex.ParamName);
    }
}
