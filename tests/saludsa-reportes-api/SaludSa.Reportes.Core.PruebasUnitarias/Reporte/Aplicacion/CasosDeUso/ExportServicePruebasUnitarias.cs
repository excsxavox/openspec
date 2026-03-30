using System.Dynamic;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using Reportes.Dominio.Entidades;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ExportService"/>.
/// </summary>
public class ExportServicePruebasUnitarias
{
    /// <summary>
    /// Registra <see cref="ConsultarDetallePagosGrupalesCasoDeUso"/> con repositorio simulado para la segunda hoja del Excel.
    /// </summary>
    private static void RegistrarCasoDeUsoDetallePagosGrupalesSegundaHoja(ServiceCollection services)
    {
        var mockRepo = new Mock<IDetallePagosRepositorio>();
        mockRepo
            .Setup(r => r.ConsultarDetallePagosGrupalesFilasDetalleAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteDetallePagosGrupalesDetalleFilaDto>());
        services.AddSingleton(new ConsultarDetallePagosGrupalesCasoDeUso(mockRepo.Object, Mock.Of<ILoggerPort>()));
    }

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

    [Fact]
    public async Task ExportAsync_TipoReporteNoConfigurado_DeberiaLanzarInvalidOperationExceptionConNotSupportedInterno()
    {
        var mockServiceProvider = new Mock<IServiceProvider>();
        var mockConfiguration = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ExportService(mockServiceProvider.Object, mockConfiguration.Object, mockLogger.Object);

        using var doc = JsonDocument.Parse("{\"fechaHasta\": \"31/12/2024\"}");
        var filtros = doc.RootElement.Clone();
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Reporte Test",
            "archivo.xlsx",
            filtros);

        var tipoNoSoportado = (TipoReporte)999;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(tipoNoSoportado, request));

        Assert.Contains("999", ex.Message);
        Assert.Contains("Error al exportar", ex.Message);
        Assert.IsType<NotSupportedException>(ex.InnerException);
    }

    [Fact]
    public async Task ExportAsync_ConExcepcionEnProveedor_DeberiaEnvolverEnInvalidOperationExceptionYRegistrarLog()
    {
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de base de datos"));

        var services = new ServiceCollection();
        services.AddSingleton<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(Mock.Of<IReporteBuilder>());
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, mockLogger.Object);

        using var docEx = JsonDocument.Parse("{\"fechaHasta\": \"31/12/2024\"}");
        var filtrosEx = docEx.RootElement.Clone();
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Reporte Ventas",
            "ventas.xlsx",
            filtrosEx);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(TipoReporte.Ventas, request));

        Assert.Contains("Ventas", ex.Message);
        Assert.Contains("Error al exportar", ex.Message);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al exportar")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ExportAsync_ExitosoConDatosVacios_DeberiaRetornarArchivoYCantidadCero()
    {
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteVentasItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3, 4, 5]);

        var mockExportStrategy = new Mock<IExportStrategy>();

        var services = new ServiceCollection();
        services.AddSingleton<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(mockExportStrategy.Object);
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, mockLogger.Object);

        using var docVacio = JsonDocument.Parse("{\"fechaHasta\": \"31/12/2024\"}");
        var filtrosVacio = docVacio.RootElement.Clone();
        var requestVacio = new ExportarReporteRequest(
            ExportType.Excel,
            "Reporte Ventas",
            "ventas.xlsx",
            filtrosVacio);

        var (archivoBytes, cantidadRegistros) = await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(
            TipoReporte.Ventas, requestVacio);

        Assert.NotNull(archivoBytes);
        Assert.Equal(5, archivoBytes.Length);
        Assert.Equal(0, cantidadRegistros);
        mockBuilder.Verify(b => b.AddHeader(It.IsAny<string>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>()), Times.Once);
        mockBuilder.Verify(b => b.AddMensajeSinDatos(It.IsAny<string>()), Times.Once);
        mockBuilder.Verify(b => b.Build(), Times.Once);
    }

    [Fact]
    public async Task ExportAsync_TipoReporteDetallePagos_DeberiaUsarProviderYRetornarArchivo()
    {
        var mockProvider = new Mock<IReporteDataProvider<ReporteDetallePagosExportarRequest, ReporteDetallePagosItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteDetallePagosExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteDetallePagosItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3, 4, 5]);

        var services = new ServiceCollection();
        services.AddSingleton<IReporteDataProvider<ReporteDetallePagosExportarRequest, ReporteDetallePagosItemDto>>(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, mockLogger.Object);

        using var doc = JsonDocument.Parse("{\"fechaHasta\": \"09/02/2026\", \"fechaDesde\": \"01/02/2026\"}");
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Detalle de Pagos",
            "RptDetallePagos.xlsx",
            doc.RootElement.Clone());

        var (archivoBytes, cantidadRegistros) = await servicio.ExportAsync<ReporteDetallePagosExportarRequest, ReporteDetallePagosItemDto>(
            TipoReporte.DetallePagos, request);

        Assert.NotNull(archivoBytes);
        Assert.Equal(5, archivoBytes.Length);
        Assert.Equal(0, cantidadRegistros);
        mockProvider.Verify(p => p.ObtenerDatosAsync(It.IsAny<ReporteDetallePagosExportarRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportAsync_TipoReporteDetallePagosGrupales_DeberiaUsarProviderYRetornarArchivo()
    {
        var mockProvider = new Mock<IReporteDataProvider<ReporteDetallePagosExportarRequest, ReporteDetallePagosGrupalesItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteDetallePagosExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteDetallePagosGrupalesItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3, 4, 5]);

        var services = new ServiceCollection();
        services.AddSingleton<IReporteDataProvider<ReporteDetallePagosExportarRequest, ReporteDetallePagosGrupalesItemDto>>(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        RegistrarCasoDeUsoDetallePagosGrupalesSegundaHoja(services);
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, mockLogger.Object);

        using var doc = JsonDocument.Parse("{\"fechaHasta\": \"09/02/2026\", \"fechaDesde\": \"01/02/2026\"}");
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Detalle de Pagos Grupales",
            "RptDetallePagosGrupales.xlsx",
            doc.RootElement.Clone());

        var (archivoBytes, cantidadRegistros) = await servicio.ExportAsync<ReporteDetallePagosExportarRequest, ReporteDetallePagosGrupalesItemDto>(
            TipoReporte.DetallePagosGrupales, request);

        Assert.NotNull(archivoBytes);
        Assert.Equal(5, archivoBytes.Length);
        Assert.Equal(0, cantidadRegistros);
        mockProvider.Verify(p => p.ObtenerDatosAsync(It.IsAny<ReporteDetallePagosExportarRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        mockBuilder.Verify(
            b => b.AgregarTablaDetallePagosGrupalesSegundaHoja(
                It.IsAny<List<ReporteDetallePagosGrupalesDetalleFilaDto>>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    /// <summary>
    /// Detalle Pagos Grupales: cabecera sin zonificación ni Asesor aunque el JSON los envíe; sí Perfil cuando aplica.
    /// </summary>
    [Fact]
    public async Task ExportAsync_DetallePagosGrupales_ConZonificacionVendedorYPerfil_DeberiaCabeceraSoloPerfil()
    {
        var mockProvider = new Mock<IReporteDataProvider<ReporteDetallePagosExportarRequest, ReporteDetallePagosGrupalesItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteDetallePagosExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteDetallePagosGrupalesItemDto>());

        IReadOnlyList<(string Etiqueta, string Valor)>? filtrosCabecera = null;
        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3, 4, 5]);
        mockBuilder
            .Setup(b => b.SetFiltrosProductosYZonificacion(
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>(
                (_, _, _, fz) => filtrosCabecera = fz);

        var services = new ServiceCollection();
        services.AddSingleton<IReporteDataProvider<ReporteDetallePagosExportarRequest, ReporteDetallePagosGrupalesItemDto>>(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        RegistrarCasoDeUsoDetallePagosGrupalesSegundaHoja(services);
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, mockLogger.Object);

        using var doc = JsonDocument.Parse(
            """
            {
              "fechaHasta": "09/02/2026",
              "fechaDesde": "01/02/2026",
              "region": ["99"],
              "zona": ["77"],
              "agencia": ["88"],
              "sucursal": ["55"],
              "provincia": ["44"],
              "ciudad": ["33"],
              "vendedores": ["123"],
              "perfiles": ["PerfilTest"]
            }
            """);
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Detalle de Pagos Grupales",
            "RptDetallePagosGrupales.xlsx",
            doc.RootElement.Clone());

        await servicio.ExportAsync<ReporteDetallePagosExportarRequest, ReporteDetallePagosGrupalesItemDto>(
            TipoReporte.DetallePagosGrupales, request);

        Assert.NotNull(filtrosCabecera);
        var etiquetas = filtrosCabecera!.Select(t => t.Etiqueta).ToList();
        Assert.DoesNotContain("Asesor", etiquetas);
        Assert.Single(filtrosCabecera);
        var perfil = Assert.Single(filtrosCabecera, t => t.Etiqueta == "Perfil");
        Assert.Equal("PerfilTest", perfil.Valor);
        mockBuilder.Verify(
            b => b.AgregarTablaDetallePagosGrupalesSegundaHoja(
                It.IsAny<List<ReporteDetallePagosGrupalesDetalleFilaDto>>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ExportAsync_ExitosoConDatos_DeberiaRetornarArchivoYCantidadCorrecta()
    {
        var datos = new List<ReporteVentasItemDto>
        {
            new ReporteVentasItemDto(
                "Sucursal A", "V001", "Vendedor 1", "C001", "Cliente 1",
                "CERT-001", new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), "Sí", "Contado", "Cuenta Ahorros",
                "15/01/2024", "Directa", "Activo", 100.50m, "Plan Básico", "Plan Básico")
        };

        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.Build()).Returns([10, 20, 30]);

        var mockExportStrategy = new Mock<IExportStrategy>();

        var services = new ServiceCollection();
        services.AddSingleton<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(mockExportStrategy.Object);
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, mockLogger.Object);

        using var docDatos = JsonDocument.Parse("{\"fechaHasta\": \"31/12/2024\"}");
        var filtrosDatos = docDatos.RootElement.Clone();
        var requestDatos = new ExportarReporteRequest(
            ExportType.Excel,
            "Reporte Ventas",
            "ventas.xlsx",
            filtrosDatos);

        var (archivoBytes, cantidadRegistros) = await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(
            TipoReporte.Ventas, requestDatos);

        Assert.NotNull(archivoBytes);
        Assert.Equal(3, archivoBytes.Length);
        Assert.Equal(1, cantidadRegistros);
        mockBuilder.Verify(b => b.AddTable(It.IsAny<List<ReporteVentasItemDto>>(), It.IsAny<Dictionary<string, string>?>()), Times.Once);
    }

    /// <summary>
    /// Verifica que cuando seleccionadoTodos contiene "grupoProducto", el filtro se muestre como "Todos" en lugar del detalle.
    /// </summary>
    [Fact]
    public async Task ExportAsync_ConSeleccionadoTodosGrupoProducto_DeberiaPasarTodosAlBuilder()
    {
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteVentasItemDto>());

        string? grupoProductosRecibido = null;
        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.SetFiltrosProductosYZonificacion(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>?>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>((g, p, pl, fz) => grupoProductosRecibido = g);
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "seleccionadoTodos": ["grupoProducto"],
                "grupoProducto": ["13", "3", "39", "46"],
                "productos": ["3", "56"],
                "plan": ["1"],
                "fechaHasta": "31/12/2024"
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "Reporte", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(TipoReporte.Ventas, request);

        Assert.Equal("Todos", grupoProductosRecibido);
    }

    /// <summary>
    /// Verifica que cuando seleccionadoTodos contiene "productos", el filtro se muestre como "Todos".
    /// </summary>
    [Fact]
    public async Task ExportAsync_ConSeleccionadoTodosProductos_DeberiaPasarTodosAlBuilder()
    {
        string? productosRecibido = null;
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteVentasItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.SetFiltrosProductosYZonificacion(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>?>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>((g, p, _, _) => productosRecibido = p);
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "seleccionadoTodos": ["productos"],
                "grupoProducto": ["13"],
                "productos": ["3", "56", "16"],
                "fechaHasta": "31/12/2024"
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "Reporte", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(TipoReporte.Ventas, request);

        Assert.Equal("Todos", productosRecibido);
    }

    /// <summary>
    /// Verifica que cuando seleccionadoTodos contiene "producto" (singular), el filtro se muestre como "Todos".
    /// </summary>
    [Fact]
    public async Task ExportAsync_ConSeleccionadoTodosProducto_DeberiaPasarTodosAlBuilder()
    {
        string? productosRecibido = null;
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteVentasItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.SetFiltrosProductosYZonificacion(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>?>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>((g, p, _, _) => productosRecibido = p);
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "seleccionadoTodos": ["producto"],
                "grupoProducto": ["13"],
                "productos": ["3", "56", "16"],
                "fechaHasta": "31/12/2024"
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "Reporte", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(TipoReporte.Ventas, request);

        Assert.Equal("Todos", productosRecibido);
    }

    /// <summary>
    /// Verifica que cuando seleccionadoTodos contiene "plan", el filtro se muestre como "Todos".
    /// </summary>
    [Fact]
    public async Task ExportAsync_ConSeleccionadoTodosPlan_DeberiaPasarTodosAlBuilder()
    {
        string? planRecibido = null;
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteVentasItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.SetFiltrosProductosYZonificacion(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>?>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>((g, p, pl, _) => planRecibido = pl);
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "seleccionadoTodos": ["plan"],
                "grupoProducto": ["13"],
                "productos": ["3"],
                "plan": ["1", "2"],
                "fechaHasta": "31/12/2024"
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "Reporte", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(TipoReporte.Ventas, request);

        Assert.Equal("Todos", planRecibido);
    }

    /// <summary>
    /// Verifica que cuando seleccionadoTodos contiene "asesor", el filtro Asesor muestre "Todos"
    /// en lugar de listar los nombres de los vendedores.
    /// </summary>
    [Fact]
    public async Task ExportAsync_ConSeleccionadoTodosAsesor_DeberiaPasarTodosEnFiltroVendedor()
    {
        IReadOnlyList<(string Etiqueta, string Valor)>? filtrosZonificacionRecibidos = null;
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteVentasItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.SetFiltrosProductosYZonificacion(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>?>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>((_, _, _, fz) => filtrosZonificacionRecibidos = fz);
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "seleccionadoTodos": ["productos", "asesor"],
                "vendedores": ["341", "478", "519", "244", "2217"],
                "filtrosNombres": {
                    "vendedores": "CYNTHIA LORENA MORILLO, ERVIN ALEXAN CARREÑO, KARINA VERONICA CALDERON"
                },
                "fechaHasta": "31/03/2023",
                "fechaDesde": "01/03/2023"
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "REPORTE DE VENTAS", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(TipoReporte.Ventas, request);

        Assert.NotNull(filtrosZonificacionRecibidos);
        var asesorFiltro = filtrosZonificacionRecibidos.FirstOrDefault(f => f.Etiqueta.Equals("Asesor", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Todos", asesorFiltro.Valor);
    }

    /// <summary>
    /// Verifica que cuando seleccionadoTodos contiene "vendedores", el filtro Asesor muestre "Todos".
    /// </summary>
    [Fact]
    public async Task ExportAsync_ConSeleccionadoTodosVendedores_DeberiaPasarTodosEnFiltroVendedor()
    {
        IReadOnlyList<(string Etiqueta, string Valor)>? filtrosZonificacionRecibidos = null;
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteVentasItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.SetFiltrosProductosYZonificacion(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>?>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>((_, _, _, fz) => filtrosZonificacionRecibidos = fz);
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "seleccionadoTodos": ["vendedores"],
                "vendedores": ["341", "478"],
                "fechaHasta": "31/03/2023"
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "REPORTE DE VENTAS", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(TipoReporte.Ventas, request);

        Assert.NotNull(filtrosZonificacionRecibidos);
        var asesorFiltro = filtrosZonificacionRecibidos.FirstOrDefault(f => f.Etiqueta.Equals("Asesor", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Todos", asesorFiltro.Valor);
    }

    /// <summary>
    /// Verifica que cuando seleccionadoTodos contiene "zona", el filtro de zonificación muestre "Todos".
    /// </summary>
    [Fact]
    public async Task ExportAsync_ConSeleccionadoTodosZona_DeberiaPasarTodosEnFiltrosZonificacion()
    {
        IReadOnlyList<(string Etiqueta, string Valor)>? filtrosZonificacionRecibidos = null;
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteVentasItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.SetFiltrosProductosYZonificacion(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>?>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>((_, _, _, fz) => filtrosZonificacionRecibidos = fz);
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "seleccionadoTodos": ["zona"],
                "grupoProducto": ["13"],
                "filtrosDinamicos": {
                    "region": ["144"],
                    "zona": ["230", "560", "193"]
                },
                "fechaHasta": "31/12/2024"
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "Reporte", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(TipoReporte.Ventas, request);

        Assert.NotNull(filtrosZonificacionRecibidos);
        var zonaFiltro = filtrosZonificacionRecibidos.FirstOrDefault(f => f.Etiqueta.Equals("Zona", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Todos", zonaFiltro.Valor);
        var regionFiltro = filtrosZonificacionRecibidos.FirstOrDefault(f => f.Etiqueta.Equals("Región", StringComparison.OrdinalIgnoreCase));
        Assert.NotEqual("Todos", regionFiltro.Valor);
    }

    /// <summary>
    /// Verifica que cuando seleccionadoTodos está vacío o no existe, los filtros se muestran con sus valores normales.
    /// </summary>
    [Fact]
    public async Task ExportAsync_SinSeleccionadoTodos_DeberiaPasarValoresRealesAlBuilder()
    {
        string? grupoProductosRecibido = null;
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteVentasItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.SetFiltrosProductosYZonificacion(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>?>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>((g, _, _, _) => grupoProductosRecibido = g);
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "grupoProducto": ["13", "3"],
                "fechaHasta": "31/12/2024"
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "Reporte", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(TipoReporte.Ventas, request);

        Assert.NotNull(grupoProductosRecibido);
        Assert.NotEqual("Todos", grupoProductosRecibido);
    }

    /// <summary>
    /// Verifica que los filtros de zonificación (region, zona, agencia, asesor) se extraen correctamente para digitalización.
    /// </summary>
    [Fact]
    public async Task ExportAsync_DigitalizacionConFiltrosZonificacion_DeberiaExtraerYResolverFiltros()
    {
        IReadOnlyList<(string Etiqueta, string Valor)>? filtrosZonificacionRecibidos = null;
        var mockProvider = new Mock<IReporteDataProvider<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteDigitalizacionExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteDigitalizacionItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.SetFiltrosProductosYZonificacion(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>?>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>((_, _, _, fz) => filtrosZonificacionRecibidos = fz);
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var mockResolver = new Mock<IResolverNombresFiltrosServicio>();
        mockResolver.Setup(r => r.ResolverNombresZonificacionAsync(It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>
            {
                { "region", "Región Costa" },
                { "zona", "Norte Este" },
                { "agencia", "Agencia Ceibos" }
            });

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        services.AddSingleton(mockResolver.Object);
        services.AddSingleton(Mock.Of<ILoggerPort>());
        services.AddSingleton<ProcesarColumnasDinamicasService>();
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "fechaHasta": "31/12/2025",
                "fechaDesde": "01/01/2025",
                "region": ["144"],
                "zona": ["193"],
                "agencia": ["657"],
                "asesor": ["guid-asesor-id"]
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "REPORTE DE DIGITALIZACIÓN", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        await servicio.ExportAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(TipoReporte.Digitalizacion, request);

        Assert.NotNull(filtrosZonificacionRecibidos);
        Assert.True(filtrosZonificacionRecibidos.Count >= 3);
        var regionFiltro = filtrosZonificacionRecibidos.FirstOrDefault(f => f.Etiqueta.Equals("Región", StringComparison.OrdinalIgnoreCase));
        var zonaFiltro = filtrosZonificacionRecibidos.FirstOrDefault(f => f.Etiqueta.Equals("Zona", StringComparison.OrdinalIgnoreCase));
        var agenciaFiltro = filtrosZonificacionRecibidos.FirstOrDefault(f => f.Etiqueta.Equals("Agencia", StringComparison.OrdinalIgnoreCase));
        var asesorFiltro = filtrosZonificacionRecibidos.FirstOrDefault(f => f.Etiqueta.Equals("Asesor", StringComparison.OrdinalIgnoreCase));
        
        Assert.NotEqual(default((string, string)), regionFiltro);
        Assert.NotEqual(default((string, string)), zonaFiltro);
        Assert.NotEqual(default((string, string)), agenciaFiltro);
        Assert.NotEqual(default((string, string)), asesorFiltro);
    }

    /// <summary>
    /// Verifica que cuando falla la resolución de zonificación vía gRPC, se continúa con los valores originales.
    /// </summary>
    [Fact]
    public async Task ExportAsync_DigitalizacionConErrorEnResolucionZonificacion_DeberiaContinuarConValoresOriginales()
    {
        IReadOnlyList<(string Etiqueta, string Valor)>? filtrosZonificacionRecibidos = null;
        var mockProvider = new Mock<IReporteDataProvider<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteDigitalizacionExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteDigitalizacionItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.SetFiltrosProductosYZonificacion(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<IReadOnlyList<(string Etiqueta, string Valor)>?>()))
            .Callback<string?, string?, string?, IReadOnlyList<(string Etiqueta, string Valor)>?>((_, _, _, fz) => filtrosZonificacionRecibidos = fz);
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var mockResolver = new Mock<IResolverNombresFiltrosServicio>();
        mockResolver.Setup(r => r.ResolverNombresZonificacionAsync(It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error gRPC"));

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        services.AddSingleton(mockResolver.Object);
        services.AddSingleton(Mock.Of<ILoggerPort>());
        services.AddSingleton<ProcesarColumnasDinamicasService>();
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "fechaHasta": "31/12/2025",
                "region": ["144"],
                "zona": ["193"]
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "REPORTE DE DIGITALIZACIÓN", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        await servicio.ExportAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(TipoReporte.Digitalizacion, request);

        // Debe continuar con los valores originales aunque falle la resolución
        Assert.NotNull(filtrosZonificacionRecibidos);
        var regionFiltro = filtrosZonificacionRecibidos.FirstOrDefault(f => f.Etiqueta.Equals("Región", StringComparison.OrdinalIgnoreCase));
        var zonaFiltro = filtrosZonificacionRecibidos.FirstOrDefault(f => f.Etiqueta.Equals("Zona", StringComparison.OrdinalIgnoreCase));
        
        Assert.NotEqual(default((string, string)), regionFiltro);
        Assert.NotEqual(default((string, string)), zonaFiltro);
        // Los valores deben ser los IDs originales ya que falló la resolución
        Assert.Contains("144", regionFiltro.Valor);
        Assert.Contains("193", zonaFiltro.Valor);

    }

    /// <summary>
    /// Verifica que la exportación de Digitalización incluya columnas dinámicas (ZONA, AGENCIA, etc.)
    /// desde DescripcionJson cuando hay datos con zonificación.
    /// </summary>
    [Fact]
    public async Task ExportAsync_DigitalizacionConDatosYDescripcionJson_DeberiaIncluirColumnasDinamicasEnExcel()
    {
        var datosConZonificacion = new List<ReporteDigitalizacionItemDto>
        {
            new(
                "CERT-001",
                "1234567890",
                "Titular Digitalización",
                "10/02/2025 09:00",
                "05/01/2025 14:30",
                "Digitalizado",
                "Sponsor Test",
                null,
                1,
                "Grupo A",
                1,
                "Producto X",
                "Plan Estándar",
                new Dictionary<string, object> { ["region"] = "REGION 01", ["zona"] = "ZONA SUR", ["agencia"] = "AGENCIA CENTRO" },
                "0987654321",
                "Vendedor Test",
                "DOC-001.pdf",
                12345,
                "{\"region\":\"REGION 01\",\"zona\":\"ZONA SUR\",\"agencia\":\"AGENCIA CENTRO\"}"
            )
        };

        List<object>? datosRecibidosEnAddTable = null;
        Dictionary<string, string>? mapeoRecibidoEnAddTable = null;

        var mockProvider = new Mock<IReporteDataProvider<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteDigitalizacionExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosConZonificacion);

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.AddTable(It.IsAny<List<ExpandoObject>>(), It.IsAny<Dictionary<string, string>?>()))
            .Callback<object, object?>((datos, mapeo) =>
            {
                datosRecibidosEnAddTable = (datos as System.Collections.IEnumerable)?.Cast<object>().ToList();
                mapeoRecibidoEnAddTable = mapeo as Dictionary<string, string>;
            });
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3, 4, 5]);

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        services.AddSingleton(Mock.Of<ILoggerPort>());
        services.AddSingleton<ProcesarColumnasDinamicasService>();
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "fechaHasta": "31/12/2025",
                "fechaDesde": "01/01/2025"
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "REPORTE DE DIGITALIZACIÓN", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        var (archivoBytes, cantidadRegistros) = await servicio.ExportAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(TipoReporte.Digitalizacion, request);

        Assert.NotNull(archivoBytes);
        Assert.Equal(1, cantidadRegistros);
        Assert.NotNull(datosRecibidosEnAddTable);
        Assert.NotEmpty(datosRecibidosEnAddTable);

        var primerRegistro = datosRecibidosEnAddTable[0] as IDictionary<string, object>;
        Assert.NotNull(primerRegistro);
        // Las claves dinámicas se convierten a PascalCase en ProcesarColumnasDinamicasService
        var regionKey = primerRegistro.Keys.FirstOrDefault(k => string.Equals(k, "region", StringComparison.OrdinalIgnoreCase));
        var zonaKey = primerRegistro.Keys.FirstOrDefault(k => string.Equals(k, "zona", StringComparison.OrdinalIgnoreCase));
        var agenciaKey = primerRegistro.Keys.FirstOrDefault(k => string.Equals(k, "agencia", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(regionKey);
        Assert.NotNull(zonaKey);
        Assert.NotNull(agenciaKey);
        Assert.Equal("REGION 01", primerRegistro[regionKey]?.ToString());
        Assert.Equal("ZONA SUR", primerRegistro[zonaKey]?.ToString());
        Assert.Equal("AGENCIA CENTRO", primerRegistro[agenciaKey]?.ToString());

        Assert.NotNull(mapeoRecibidoEnAddTable);
        // El mapeo usa las claves del JSON; los encabezados van en mayúsculas con tildes cuando aplica (REGIÓN, ZONA, AGENCIA).
        var tieneRegion = mapeoRecibidoEnAddTable.Keys.Any(k => string.Equals(k, "region", StringComparison.OrdinalIgnoreCase));
        var tieneZona = mapeoRecibidoEnAddTable.Keys.Any(k => string.Equals(k, "zona", StringComparison.OrdinalIgnoreCase));
        var tieneAgencia = mapeoRecibidoEnAddTable.Keys.Any(k => string.Equals(k, "agencia", StringComparison.OrdinalIgnoreCase));
        Assert.True(tieneRegion, "El mapeo debe incluir region");
        Assert.True(tieneZona, "El mapeo debe incluir zona");
        Assert.True(tieneAgencia, "El mapeo debe incluir agencia");
        Assert.Equal("REGIÓN", mapeoRecibidoEnAddTable.First(kv => string.Equals(kv.Key, "region", StringComparison.OrdinalIgnoreCase)).Value);
        Assert.Equal("ZONA", mapeoRecibidoEnAddTable.First(kv => string.Equals(kv.Key, "zona", StringComparison.OrdinalIgnoreCase)).Value);
        Assert.Equal("AGENCIA", mapeoRecibidoEnAddTable.First(kv => string.Equals(kv.Key, "agencia", StringComparison.OrdinalIgnoreCase)).Value);
    }

    /// <summary>
    /// Verifica que la exportación de Cancelaciones aplique el mismo mapeo de encabezados con tilde en columnas dinámicas (REGIÓN, ZONA).
    /// </summary>
    [Fact]
    public async Task ExportAsync_CancelacionesConDescripcionJson_DeberiaMapearEncabezadosZonificacionConTilde()
    {
        var datos = new List<ReporteCancelacionesItemDto>
        {
            new()
            {
                Sponsor = "Sponsor Test",
                DescripcionJson = """{"region":"R1","zona":"Z1"}"""
            }
        };

        List<object>? datosRecibidosEnAddTable = null;
        Dictionary<string, string>? mapeoRecibidoEnAddTable = null;

        var mockProvider = new Mock<IReporteDataProvider<ReporteCancelacionesFiltrosRequest, ReporteCancelacionesItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteCancelacionesFiltrosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.AddTable(It.IsAny<List<ExpandoObject>>(), It.IsAny<Dictionary<string, string>?>()))
            .Callback<object, object?>((tabla, mapeo) =>
            {
                datosRecibidosEnAddTable = (tabla as System.Collections.IEnumerable)?.Cast<object>().ToList();
                mapeoRecibidoEnAddTable = mapeo as Dictionary<string, string>;
            });
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3, 4, 5]);

        var services = new ServiceCollection();
        services.AddSingleton<IReporteDataProvider<ReporteCancelacionesFiltrosRequest, ReporteCancelacionesItemDto>>(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        services.AddSingleton(Mock.Of<ILoggerPort>());
        services.AddSingleton<ProcesarColumnasDinamicasService>();
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        using var doc = JsonDocument.Parse("""{"fechaHasta": "31/12/2025"}""");
        var request = new ExportarReporteRequest(ExportType.Excel, "Cancelaciones", "cancelaciones.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);
        var (archivoBytes, cantidadRegistros) =
            await servicio.ExportAsync<ReporteCancelacionesFiltrosRequest, ReporteCancelacionesItemDto>(TipoReporte.Cancelaciones, request);

        Assert.NotNull(archivoBytes);
        Assert.Equal(1, cantidadRegistros);
        Assert.NotNull(mapeoRecibidoEnAddTable);
        Assert.Equal("REGIÓN", mapeoRecibidoEnAddTable.First(kv => string.Equals(kv.Key, "region", StringComparison.OrdinalIgnoreCase)).Value);
        Assert.Equal("ZONA", mapeoRecibidoEnAddTable.First(kv => string.Equals(kv.Key, "zona", StringComparison.OrdinalIgnoreCase)).Value);
        Assert.NotNull(datosRecibidosEnAddTable);
        Assert.Single(datosRecibidosEnAddTable);
    }

    /// <summary>
    /// Verifica que cuando se envía un filtro de transacción, se use el catálogo correcto (ESTADO_TRANSACCION_SINIESTRO)
    /// para resolver los nombres.
    /// </summary>
    [Fact]
    public async Task ExportAsync_ConFiltroTransaccion_DeberiaUsarCatalogoCorrecto()
    {
        // Arrange
        var mockProvider = new Mock<IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>>();
        mockProvider.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteVentasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteVentasItemDto>());

        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.Build()).Returns([1, 2, 3]);

        var mockResolver = new Mock<IResolverNombresCatalogoServicio>();
        mockResolver.Setup(r => r.ResolverNombresDesdeCatalogoAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Resolvido");

        var services = new ServiceCollection();
        services.AddSingleton(mockProvider.Object);
        services.AddSingleton(Mock.Of<IObtenerDatosSponsorParaReporteServicio>());
        services.AddSingleton(mockBuilder.Object);
        services.AddSingleton(Mock.Of<IExportStrategy>());
        services.AddSingleton(sp => new ExportStrategyFactory(sp));
        services.AddSingleton(mockResolver.Object);
        var serviceProvider = services.BuildServiceProvider();

        var mockConfiguration = new Mock<IConfiguration>();
        var filtrosJson = """
            {
                "transaccion": "3,12",
                "fechaHasta": "31/12/2024"
            }
            """;
        using var doc = JsonDocument.Parse(filtrosJson);
        var request = new ExportarReporteRequest(ExportType.Excel, "Reporte", "test.xlsx", doc.RootElement.Clone());

        var servicio = new ExportService(serviceProvider, mockConfiguration.Object, null);

        // Act
        await servicio.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(TipoReporte.Ventas, request);

        // Assert
        mockResolver.Verify(r => r.ResolverNombresDesdeCatalogoAsync(
            "ESTADO_TRANSACCION_SINIESTRO",
            "3,12",
            null,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

}
