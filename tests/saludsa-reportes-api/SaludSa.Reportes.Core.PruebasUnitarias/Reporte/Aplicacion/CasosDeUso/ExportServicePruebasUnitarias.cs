using Moq;
using Microsoft.Extensions.Configuration;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using Reportes.Dominio.Entidades;
using SaludSa.Compartido.Logging.Abstractions;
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
        var mockLogger = new Mock<ILoggerPort>();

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
        var mockLogger = new Mock<ILoggerPort>();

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
        var mockLogger = new Mock<ILoggerPort>();

        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportService(mockServiceProvider.Object, null!, mockLogger.Object));
        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaInstanciarseCorrectamente()
    {
        // Arrange - el logger es opcional (ILoggerPort?)
        var mockServiceProvider = new Mock<IServiceProvider>();
        var mockConfiguration = new Mock<IConfiguration>();

        // Act
        var servicio = new ExportService(mockServiceProvider.Object, mockConfiguration.Object, null);

        // Assert
        Assert.NotNull(servicio);
    }
}
