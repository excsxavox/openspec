using Moq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using Reportes.Dominio.Entidades;
using System.Text.Json;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias simplificadas para ExportService.
/// </summary>
public class ExportServicePruebasUnitarias
{
    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        // Arrange
        var mockServiceProvider = new Mock<IServiceProvider>();
        var mockConfiguration = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILogger<ExportService>>();

        // Act
        var servicio = new ExportService(mockServiceProvider.Object, mockConfiguration.Object, mockLogger.Object);

        // Assert
        Assert.NotNull(servicio);
    }

    [Fact]
    public void Constructor_ConServiceProviderNull_DeberiaLanzarArgumentNullException()
    {
        // Arrange
        var mockConfiguration = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILogger<ExportService>>();

        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportService(null!, mockConfiguration.Object, mockLogger.Object));
        Assert.Equal("serviceProvider", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        // Arrange
        var mockServiceProvider = new Mock<IServiceProvider>();
        var mockLogger = new Mock<ILogger<ExportService>>();

        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportService(mockServiceProvider.Object, null!, mockLogger.Object));
        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        // Arrange
        var mockServiceProvider = new Mock<IServiceProvider>();
        var mockConfiguration = new Mock<IConfiguration>();

        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportService(mockServiceProvider.Object, mockConfiguration.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }
}
