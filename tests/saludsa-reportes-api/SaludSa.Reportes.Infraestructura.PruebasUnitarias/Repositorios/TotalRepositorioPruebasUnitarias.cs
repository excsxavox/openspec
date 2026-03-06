using Microsoft.EntityFrameworkCore;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Contratos;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="TotalRepositorio"/>.
/// </summary>
public class TotalRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly TotalRepositorio _repositorio;

    public TotalRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new TotalRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object);
    }

    /// <summary>
    /// Crea un DbContext en memoria para pruebas.
    /// </summary>
    private static ReportesDbContext CrearContextoInMemory()
    {
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ReportesDbContext(options);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TotalRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TotalRepositorio(_mockDbContextFactory.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConTipoFechaCobroYSinDatos_DeberiaRetornarListaVacia()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaCobro
        );
        var pagina = 1;
        var tamanoPagina = 10;
        var cancellationToken = CancellationToken.None;

        var context = CrearContextoInMemory();
        _mockDbContextFactory.Setup(f => f.CreateDbContextAsync(cancellationToken)).ReturnsAsync(context);

        // Act
        var result = await _repositorio.ConsultarTotalesAsync(request, pagina, tamanoPagina, cancellationToken);

        // Assert
        Assert.NotNull(result.Datos);
        Assert.Empty(result.Datos);
        Assert.Equal(0, result.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConTipoFechaVentaYSinDatos_DeberiaRetornarListaVacia()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta
        );
        var pagina = 1;
        var tamanoPagina = 10;
        var cancellationToken = CancellationToken.None;

        var context = CrearContextoInMemory();
        _mockDbContextFactory.Setup(f => f.CreateDbContextAsync(cancellationToken)).ReturnsAsync(context);

        // Act
        var result = await _repositorio.ConsultarTotalesAsync(request, pagina, tamanoPagina, cancellationToken);

        // Assert
        Assert.NotNull(result.Datos);
        Assert.Empty(result.Datos);
        Assert.Equal(0, result.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConExcepcion_DeberiaLanzarInvalidOperationExceptionYLoggearError()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta
        );
        var pagina = 1;
        var tamanoPagina = 10;
        var cancellationToken = CancellationToken.None;

        _mockDbContextFactory.Setup(f => f.CreateDbContextAsync(cancellationToken))
            .ThrowsAsync(new Exception("Database error"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarTotalesAsync(request, pagina, tamanoPagina, cancellationToken));

        Assert.Contains("Error al consultar totales", ex.Message);
        _mockLogger.Verify(l => l.Error(It.Is<string>(s => s.Contains("Error al consultar totales")), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConTipoFechaCobroYSinDatos_DeberiaRetornarListaVacia()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaCobro
        );
        var cancellationToken = CancellationToken.None;

        var context = CrearContextoInMemory();
        _mockDbContextFactory.Setup(f => f.CreateDbContextAsync(cancellationToken)).ReturnsAsync(context);

        // Act
        var result = await _repositorio.ConsultarTotalesParaExportarAsync(request, cancellationToken);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConTipoFechaVentaYSinDatos_DeberiaRetornarListaVacia()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta
        );
        var cancellationToken = CancellationToken.None;

        var context = CrearContextoInMemory();
        _mockDbContextFactory.Setup(f => f.CreateDbContextAsync(cancellationToken)).ReturnsAsync(context);

        // Act
        var result = await _repositorio.ConsultarTotalesParaExportarAsync(request, cancellationToken);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConExcepcion_DeberiaLanzarInvalidOperationExceptionYLoggearError()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta
        );
        var cancellationToken = CancellationToken.None;

        _mockDbContextFactory.Setup(f => f.CreateDbContextAsync(cancellationToken))
            .ThrowsAsync(new Exception("Database error"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarTotalesParaExportarAsync(request, cancellationToken));

        Assert.Contains("Error al consultar totales para exportar", ex.Message);
        _mockLogger.Verify(l => l.Error(It.Is<string>(s => s.Contains("Error al consultar totales para exportar")), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    // Additional tests for different scenarios can be added here, such as with data, different filters, etc.
    // For brevity, focusing on main flows: constructor validation, empty results, and exceptions.
}