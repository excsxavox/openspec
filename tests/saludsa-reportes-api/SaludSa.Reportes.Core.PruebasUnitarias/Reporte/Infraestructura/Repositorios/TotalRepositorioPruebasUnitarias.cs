using Moq;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Infraestructura.Repositorios;

/// <summary>
/// Pruebas unitarias para TotalRepositorio.
/// Nota: Las pruebas de integración con Entity Framework requieren un contexto real o in-memory.
/// Estas pruebas se enfocan en validación de parámetros y manejo de excepciones.
/// </summary>
public class TotalRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILogger<TotalRepositorio>> _mockLogger;
    private readonly TotalRepositorio _repositorio;

    public TotalRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILogger<TotalRepositorio>>();
        _mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _repositorio = new TotalRepositorio(_mockDbContextFactory.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new TotalRepositorio(null!, _mockLogger.Object));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new TotalRepositorio(_mockDbContextFactory.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        // Arrange & Act
        var repositorio = new TotalRepositorio(_mockDbContextFactory.Object, _mockLogger.Object);

        // Assert
        Assert.NotNull(repositorio);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "fecha inválida",
            TipoFecha: TipoFecha.FechaVenta
        );

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _repositorio.ConsultarTotalesAsync(request, 1, 10));
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaDesdeInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "fecha inválida"
        );

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _repositorio.ConsultarTotalesAsync(request, 1, 10));
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConExcepcionDelDbContext_DeberiaLanzarExcepcion()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesAsync(request, 1, 10));
        
        Assert.Contains("Error de conexión", ex.Message);
        _mockLogger.Verify(
            l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => true),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "fecha inválida",
            TipoFecha: TipoFecha.FechaVenta
        );

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _repositorio.ConsultarTotalesParaExportarAsync(request));
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaDesdeInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "fecha inválida"
        );

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _repositorio.ConsultarTotalesParaExportarAsync(request));
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConExcepcionDelDbContext_DeberiaLanzarExcepcion()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesParaExportarAsync(request));
        
        Assert.Contains("Error de conexión", ex.Message);
        _mockLogger.Verify(
            l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => true),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
