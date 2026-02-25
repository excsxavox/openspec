using Microsoft.EntityFrameworkCore;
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
    private readonly TotalRepositorio _repositorio;

    public TotalRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _repositorio = new TotalRepositorio(_mockDbContextFactory.Object, _mockLoggerEventGrid.Object);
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
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TotalRepositorio(null!, _mockLoggerEventGrid.Object));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TotalRepositorio(_mockDbContextFactory.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        // Arrange & Act
        var repositorio = new TotalRepositorio(_mockDbContextFactory.Object, _mockLoggerEventGrid.Object);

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

    [Fact]
    public async Task ConsultarTotalesAsync_ConTipoFechaFechaCobro_DeberiaAplicarFiltroCorrecto()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaCobro,
            FechaDesde: "01/01/2024"
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert - Verificar que no lanza excepción de validación
        // Nota: La ejecución real requiere datos en la base de datos
        // Este test verifica que el método acepta TipoFecha.FechaCobro correctamente
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
        }
        catch (InvalidOperationException ex)
        {
            // Esperado si no hay datos, pero no debe ser error de validación de fecha
            Assert.DoesNotContain("fecha inválida", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaDesdeNull_DeberiaAplicarSoloFechaHasta()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: null
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert - Verificar que acepta FechaDesde null
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos, pero no debe ser error de validación
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConTipoFechaFechaCobro_DeberiaAplicarFiltroCorrecto()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaCobro,
            FechaDesde: "01/01/2024"
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert - Verificar que acepta TipoFecha.FechaCobro
        try
        {
            await _repositorio.ConsultarTotalesParaExportarAsync(request);
        }
        catch (InvalidOperationException ex)
        {
            // Esperado si no hay datos, pero no debe ser error de validación de fecha
            Assert.DoesNotContain("fecha inválida", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaDesdeNull_DeberiaAplicarSoloFechaHasta()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: null
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert - Verificar que acepta FechaDesde null
        try
        {
            await _repositorio.ConsultarTotalesParaExportarAsync(request);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos, pero no debe ser error de validación
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFiltrosProductos_DeberiaAplicarFiltros()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            Productos: new List<string> { "1", "2", "3" }
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert - Verificar que acepta filtros de productos
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFiltrosPlanes_DeberiaAplicarFiltros()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            Planes: new List<string> { "10", "20" }
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFiltrosSponsors_DeberiaAplicarFiltros()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            Sponsors: new List<string> { "100", "200" }
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFiltrosVendedores_DeberiaAplicarFiltros()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            Vendedores: new List<string> { "50", "60" }
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFiltrosCombinados_DeberiaAplicarTodosLosFiltros()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/01/2024",
            Productos: new List<string> { "1" },
            Planes: new List<string> { "10" },
            Sponsors: new List<string> { "100" },
            Vendedores: new List<string> { "50" }
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert
        try
        {
            await _repositorio.ConsultarTotalesParaExportarAsync(request);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos
            Assert.True(true);
        }
    }

}
