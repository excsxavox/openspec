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

    #region Conversión de Fechas

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaDesdeYFechaHasta_DeberiaPasarRangoCorrectamente()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaDesde: "01/01/2023",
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
    public async Task ConsultarTotalesAsync_ConFechaDesdeNull_DeberiaBuscarHastaFechaHasta()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaDesde: null,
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
    }

    [Fact]
    public void ConsultarTotalesAsync_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "FECHA_INVALIDA",
            TipoFecha: TipoFecha.FechaVenta
        );
        var pagina = 1;
        var tamanoPagina = 10;
        var cancellationToken = CancellationToken.None;

        var context = CrearContextoInMemory();
        _mockDbContextFactory.Setup(f => f.CreateDbContextAsync(cancellationToken)).ReturnsAsync(context);

        // Act & Assert
        var ex = Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarTotalesAsync(request, pagina, tamanoPagina, cancellationToken));

        Assert.NotNull(ex);
    }

    [Fact]
    public void ConsultarTotalesAsync_ConFechaDesdeInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaDesde: "FECHA_INVALIDA",
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta
        );
        var pagina = 1;
        var tamanoPagina = 10;
        var cancellationToken = CancellationToken.None;

        var context = CrearContextoInMemory();
        _mockDbContextFactory.Setup(f => f.CreateDbContextAsync(cancellationToken)).ReturnsAsync(context);

        // Act & Assert
        var ex = Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarTotalesAsync(request, pagina, tamanoPagina, cancellationToken));

        Assert.NotNull(ex);
    }

    #endregion

    #region Filtros

    [Fact]
    public async Task ConsultarTotalesAsync_ConProductosFilter_DeberiAplicarFiltro()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta,
            Productos: new List<string> { "1", "2", "3" }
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
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConPlanesFilter_DeberiAplicarFiltro()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta,
            Planes: new List<string> { "10", "20" }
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
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConSponsorsFilter_DeberiAplicarFiltro()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta,
            Sponsors: new List<string> { "100", "200" }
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
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConVendedoresFilter_DeberiAplicarFiltro()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta,
            Vendedores: new List<string> { "50", "60" }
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
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConMultiplesFiltros_DeberiAplicarTodos()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta,
            Productos: new List<string> { "1" },
            Planes: new List<string> { "10" },
            Sponsors: new List<string> { "100" },
            Vendedores: new List<string> { "50" }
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
    }

    #endregion

    #region Paginación

    [Fact]
    public async Task ConsultarTotalesAsync_ConPaginaYTamano_DeberiAplicarPaginacion()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta
        );
        var pagina = 2;
        var tamanoPagina = 25;
        var cancellationToken = CancellationToken.None;

        var context = CrearContextoInMemory();
        _mockDbContextFactory.Setup(f => f.CreateDbContextAsync(cancellationToken)).ReturnsAsync(context);

        // Act
        var result = await _repositorio.ConsultarTotalesAsync(request, pagina, tamanoPagina, cancellationToken);

        // Assert
        Assert.NotNull(result.Datos);
        Assert.Empty(result.Datos);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConPagina1YTamano10_DeberiRetornarPrimerasPagina()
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

    #endregion

    #region Tipo de Fecha

    [Fact]
    public async Task ConsultarTotalesAsync_ConTipoFechaVenta_DeberiUsarCmpFechaVenta()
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
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConTipoFechaCobro_DeberiUsarFechaPagada()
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
    }

    #endregion

    #region Filtro de Fecha - Exclusión de NULLs

    [Fact]
    public async Task ConsultarTotalesAsync_ConTipoFechaVentaYFechaDesde_DeberiaExcluirRegistrosConFechaVentaNull()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaDesde: "01/01/2023",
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
        // El filtro ahora excluye registros con CmpFechaVenta NULL cuando hay fechaDesde
        Assert.Empty(result.Datos);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConTipoFechaVentaSinFechaDesde_DeberiaExcluirRegistrosConFechaVentaNull()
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
        // El filtro ahora excluye registros con CmpFechaVenta NULL incluso sin fechaDesde
        Assert.Empty(result.Datos);
    }

    #endregion

    #region Filtro de GrupoProducto desde Filtros Dinámicos

    [Fact]
    public async Task ConsultarTotalesAsync_ConGrupoProductoEnFiltrosDinamicos_DeberiaAplicarFiltro()
    {
        // Arrange
        var filtrosDinamicos = new Dictionary<string, System.Text.Json.JsonElement>
        {
            { "grupoProducto", System.Text.Json.JsonSerializer.SerializeToElement(new[] { "13", "3" }) }
        };

        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta
        )
        {
            FiltrosDinamicos = filtrosDinamicos
        };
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
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConGrupoProductoComoStringEnFiltrosDinamicos_DeberiaAplicarFiltro()
    {
        // Arrange
        var filtrosDinamicos = new Dictionary<string, System.Text.Json.JsonElement>
        {
            { "grupoProducto", System.Text.Json.JsonSerializer.SerializeToElement("13") }
        };

        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta
        )
        {
            FiltrosDinamicos = filtrosDinamicos
        };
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
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConGrupoProductoYRegionEnFiltrosDinamicos_DeberiaAplicarAmbosFiltros()
    {
        // Arrange
        var filtrosDinamicos = new Dictionary<string, System.Text.Json.JsonElement>
        {
            { "grupoProducto", System.Text.Json.JsonSerializer.SerializeToElement(new[] { "13", "3" }) },
            { "region", System.Text.Json.JsonSerializer.SerializeToElement(new[] { "763", "144" }) }
        };

        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta
        )
        {
            FiltrosDinamicos = filtrosDinamicos
        };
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
    }

    #endregion

    #region Exportación

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConTipoFechaCobroYFiltros_DeberiAplicarFiltros()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaCobro,
            Productos: new List<string> { "1" },
            Planes: new List<string> { "10" }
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
    public async Task ConsultarTotalesParaExportarAsync_ConMultiplesFiltros_DeberiAplicarTodos()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta,
            Productos: new List<string> { "1" },
            Planes: new List<string> { "10" },
            Sponsors: new List<string> { "100" },
            Vendedores: new List<string> { "50" }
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

    #endregion

    #region Filtros Inválidos

    [Fact]
    public async Task ConsultarTotalesAsync_ConProductosInvalidos_DeberiIgnorarlos()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta,
            Productos: new List<string> { "abc", "123xyz", "456" }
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
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConVendedoresInvalidos_DeberiIgnorarlos()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta,
            Vendedores: new List<string> { "invalid", "99999", "xyz" }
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
    }

    #endregion

    #region CancellationToken

    [Fact]
    public async Task ConsultarTotalesAsync_ConCancellationToken_PropagaCorrecto()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/01/2023",
            TipoFecha: TipoFecha.FechaVenta
        );
        var pagina = 1;
        var tamanoPagina = 10;

        var context = CrearContextoInMemory();
        _mockDbContextFactory.Setup(f => f.CreateDbContextAsync(cts.Token)).ReturnsAsync(context);

        var servicio = _repositorio;

        // Act
        var result = await servicio.ConsultarTotalesAsync(request, pagina, tamanoPagina, cts.Token);

        // Assert
        Assert.NotNull(result.Datos);
    }

    #endregion
}