using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Infraestructura.Repositorios;

/// <summary>
/// Pruebas unitarias para TotalRepositorio.
/// Nota: Las pruebas de integración con Entity Framework requieren un contexto real o in-memory.
/// Estas pruebas se enfocan en validación de parámetros y manejo de excepciones.
/// </summary>
public class TotalRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly Mock<ILogger<TotalRepositorio>> _mockLogger;
    private readonly TotalRepositorio _repositorio;

    public TotalRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _mockLogger = new Mock<ILogger<TotalRepositorio>>();
        _repositorio = new TotalRepositorio(_mockDbContextFactory.Object, _mockLoggerEventGrid.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TotalRepositorio(null!, _mockLoggerEventGrid.Object, _mockLogger.Object));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TotalRepositorio(_mockDbContextFactory.Object, null!, _mockLogger.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TotalRepositorio(_mockDbContextFactory.Object, _mockLoggerEventGrid.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        // Arrange & Act
        var repositorio = new TotalRepositorio(_mockDbContextFactory.Object, _mockLoggerEventGrid.Object, _mockLogger.Object);

        // Assert
        Assert.NotNull(repositorio);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaHastaInvalida_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "fecha inválida",
            TipoFecha: TipoFecha.FechaVenta
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesAsync(request, 1, 10));
        
        // Verificar que la excepción interna es ArgumentException
        Assert.NotNull(ex.InnerException);
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Contains("fecha inválida", ex.InnerException.Message);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaDesdeInvalida_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "fecha inválida"
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesAsync(request, 1, 10));
        
        // Verificar que la excepción interna es ArgumentException
        Assert.NotNull(ex.InnerException);
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Contains("fecha inválida", ex.InnerException.Message);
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
        
        // Verificar que la excepción interna contiene el mensaje de error de conexión
        Assert.NotNull(ex.InnerException);
        Assert.Contains("Error de conexión", ex.InnerException.Message);
        _mockLoggerEventGrid.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al consultar totales")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaHastaInvalida_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "fecha inválida",
            TipoFecha: TipoFecha.FechaVenta
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesParaExportarAsync(request));
        
        // Verificar que la excepción interna es ArgumentException
        Assert.NotNull(ex.InnerException);
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Contains("fecha inválida", ex.InnerException.Message);
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaDesdeInvalida_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "fecha inválida"
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesParaExportarAsync(request));
        
        // Verificar que la excepción interna es ArgumentException
        Assert.NotNull(ex.InnerException);
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Contains("fecha inválida", ex.InnerException.Message);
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
        
        // Verificar que la excepción interna contiene el mensaje de error de conexión
        Assert.NotNull(ex.InnerException);
        Assert.Contains("Error de conexión", ex.InnerException.Message);
        _mockLoggerEventGrid.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al consultar totales para exportar")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

}
