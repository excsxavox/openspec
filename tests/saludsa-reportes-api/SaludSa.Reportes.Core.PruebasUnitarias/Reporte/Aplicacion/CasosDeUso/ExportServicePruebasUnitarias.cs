using Moq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
/// Pruebas unitarias para ExportService.
/// </summary>
public class ExportServicePruebasUnitarias
{
    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<ILogger<ExportService>> _mockLogger;
    private readonly Mock<IReporteDataProvider<ReporteTotalExportarRequest, ReporteTotalItemDto>> _mockDataProvider;
    private readonly Mock<ExportStrategyFactory> _mockStrategyFactory;
    private readonly Mock<IExportStrategy> _mockExportStrategy;
    private readonly Mock<IReporteBuilder> _mockReporteBuilder;
    private readonly Mock<ProcesarColumnasDinamicasService> _mockProcesarColumnasDinamicas;
    private readonly ExportService _servicio;

    public ExportServicePruebasUnitarias()
    {
        _mockServiceProvider = new Mock<IServiceProvider>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockLogger = new Mock<ILogger<ExportService>>();
        _mockDataProvider = new Mock<IReporteDataProvider<ReporteTotalExportarRequest, ReporteTotalItemDto>>();
        _mockExportStrategy = new Mock<IExportStrategy>();
        _mockReporteBuilder = new Mock<IReporteBuilder>();
        _mockProcesarColumnasDinamicas = new Mock<ProcesarColumnasDinamicasService>(Mock.Of<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>());

        // Configurar mocks básicos
        _mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _mockExportStrategy.Setup(s => s.Tipo).Returns(ExportType.Excel);
        _mockReporteBuilder.Setup(b => b.Build()).Returns(new byte[] { 1, 2, 3, 4 });

        // Configurar ServiceProvider para resolver dependencias
        _mockServiceProvider
            .Setup(sp => sp.GetRequiredService(It.Is<Type>(t => t.Name.Contains("IReporteDataProvider"))))
            .Returns(_mockDataProvider.Object);
        
        _mockServiceProvider
            .Setup(sp => sp.GetRequiredService(typeof(ExportStrategyFactory)))
            .Returns(Mock.Of<ExportStrategyFactory>());
        
        _mockServiceProvider
            .Setup(sp => sp.GetRequiredService(typeof(IReporteBuilder)))
            .Returns(_mockReporteBuilder.Object);

        _mockServiceProvider
            .Setup(sp => sp.GetRequiredService(typeof(ProcesarColumnasDinamicasService)))
            .Returns(_mockProcesarColumnasDinamicas.Object);

        _mockStrategyFactory = new Mock<ExportStrategyFactory>(_mockServiceProvider.Object);
        _mockStrategyFactory
            .Setup(f => f.Create(It.IsAny<ExportType>()))
            .Returns(_mockExportStrategy.Object);

        _mockServiceProvider
            .Setup(sp => sp.GetRequiredService(typeof(ExportStrategyFactory)))
            .Returns(_mockStrategyFactory.Object);

        _servicio = new ExportService(_mockServiceProvider.Object, _mockConfiguration.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConServiceProviderNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new ExportService(null!, _mockConfiguration.Object, _mockLogger.Object));
        Assert.Equal("serviceProvider", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new ExportService(_mockServiceProvider.Object, null!, _mockLogger.Object));
        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new ExportService(_mockServiceProvider.Object, _mockConfiguration.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        // Arrange & Act
        var servicio = new ExportService(_mockServiceProvider.Object, _mockConfiguration.Object, _mockLogger.Object);

        // Assert
        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task ExportAsync_ConTipoReporteNoSoportado_DeberiaLanzarNotSupportedException()
    {
        // Arrange
        var request = new ExportarReporteRequest(
            TipoExportacion: ExportType.Excel,
            NombreReporte: "Test",
            NombreArchivo: "test.xlsx",
            Filtros: JsonDocument.Parse("{}").RootElement
        );

        // Act & Assert
        await Assert.ThrowsAsync<NotSupportedException>(async () =>
            await _servicio.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
                (TipoReporte)999, request));
    }

    [Fact]
    public async Task ExportAsync_ConTipoReporteValido_DeberiaExportarCorrectamente()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>
        {
            new ReporteTotalItemDto
            {
                Identificacion = "1234567890",
                NombresApellidos = "Juan Pérez"
            }
        };

        var filtrosJson = JsonSerializer.Serialize(new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/02/2024"
        ));

        var request = new ExportarReporteRequest(
            TipoExportacion: ExportType.Excel,
            NombreReporte: "Reporte Total",
            NombreArchivo: "reporte_total.xlsx",
            Filtros: JsonDocument.Parse(filtrosJson).RootElement
        );

        _mockDataProvider
            .Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteTotalExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        _mockProcesarColumnasDinamicas
            .Setup(s => s.ProcesarConColumnasDinamicas(It.IsAny<List<ReporteTotalItemDto>>(), It.IsAny<string>()))
            .Returns(new List<System.Dynamic.ExpandoObject>());

        // Act
        var resultado = await _servicio.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
            TipoReporte.Totales, request);

        // Assert
        Assert.NotNull(resultado.ArchivoBytes);
        Assert.Equal(1, resultado.CantidadRegistros);
        _mockDataProvider.Verify(p => p.ObtenerDatosAsync(It.IsAny<ReporteTotalExportarRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockReporteBuilder.Verify(b => b.Build(), Times.Once);
    }

    [Fact]
    public async Task ExportAsync_ConSponsorId_DeberiaObtenerLogo()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>();
        var filtrosJson = JsonSerializer.Serialize(new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta
        ));

        var request = new ExportarReporteRequest(
            TipoExportacion: ExportType.Excel,
            NombreReporte: "Reporte Total",
            NombreArchivo: "reporte_total.xlsx",
            Filtros: JsonDocument.Parse(filtrosJson).RootElement,
            SponsorId: "SPONSOR001"
        );

        _mockDataProvider
            .Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteTotalExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        _mockConfiguration.Setup(c => c["Exportacion:LogoPath"]).Returns("C:\\Logos");

        // Simular que el archivo existe
        var logoBytes = new byte[] { 1, 2, 3 };
        var tempPath = Path.Combine(Path.GetTempPath(), "SPONSOR001.png");
        await File.WriteAllBytesAsync(tempPath, logoBytes);
        
        try
        {
            _mockConfiguration.Setup(c => c["Exportacion:LogoPath"]).Returns(Path.GetTempPath());

            // Act
            var resultado = await _servicio.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
                TipoReporte.Totales, request);

            // Assert
            _mockReporteBuilder.Verify(b => b.AddLogo(It.IsAny<byte[]>()), Times.Once);
        }
        finally
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }
    }

    [Fact]
    public async Task ExportAsync_ConFiltrosInvalidos_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ExportarReporteRequest(
            TipoExportacion: ExportType.Excel,
            NombreReporte: "Reporte Total",
            NombreArchivo: "reporte_total.xlsx",
            Filtros: JsonDocument.Parse("{\"invalid\":\"json\"}").RootElement
        );

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _servicio.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
                TipoReporte.Totales, request));
    }

    [Fact]
    public async Task ExportAsync_ConDatosVacios_DeberiaAgregarMensajeSinDatos()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>();
        var filtrosJson = JsonSerializer.Serialize(new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta
        ));

        var request = new ExportarReporteRequest(
            TipoExportacion: ExportType.Excel,
            NombreReporte: "Reporte Total",
            NombreArchivo: "reporte_total.xlsx",
            Filtros: JsonDocument.Parse(filtrosJson).RootElement
        );

        _mockDataProvider
            .Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteTotalExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        // Act
        var resultado = await _servicio.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
            TipoReporte.Totales, request);

        // Assert
        _mockReporteBuilder.Verify(b => b.AddMensajeSinDatos(It.IsAny<string>()), Times.Once);
        Assert.Equal(0, resultado.CantidadRegistros);
    }

    [Fact]
    public async Task ExportAsync_ConExcepcionDelProvider_DeberiaLanzarExcepcion()
    {
        // Arrange
        var filtrosJson = JsonSerializer.Serialize(new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta
        ));

        var request = new ExportarReporteRequest(
            TipoExportacion: ExportType.Excel,
            NombreReporte: "Reporte Total",
            NombreArchivo: "reporte_total.xlsx",
            Filtros: JsonDocument.Parse(filtrosJson).RootElement
        );

        _mockDataProvider
            .Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteTotalExportarRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error del provider"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _servicio.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
                TipoReporte.Totales, request));
        
        Assert.Contains("Error del provider", ex.Message);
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
    public async Task ExportAsync_ConColumnMappings_DeberiaPasarMapeoAlBuilder()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>
        {
            new ReporteTotalItemDto { Identificacion = "1234567890" }
        };

        var columnMappings = new Dictionary<string, string>
        {
            { "Identificacion", "IDENTIFICACIÓN" },
            { "NombresApellidos", "NOMBRE COMPLETO" }
        };

        var filtrosJson = JsonSerializer.Serialize(new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta
        ));

        var request = new ExportarReporteRequest(
            TipoExportacion: ExportType.Excel,
            NombreReporte: "Reporte Total",
            NombreArchivo: "reporte_total.xlsx",
            Filtros: JsonDocument.Parse(filtrosJson).RootElement,
            ColumnMappings: columnMappings
        );

        _mockDataProvider
            .Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteTotalExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        _mockProcesarColumnasDinamicas
            .Setup(s => s.ProcesarConColumnasDinamicas(It.IsAny<List<ReporteTotalItemDto>>(), It.IsAny<string>()))
            .Returns(new List<System.Dynamic.ExpandoObject>());

        // Act
        await _servicio.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
            TipoReporte.Totales, request);

        // Assert
        _mockReporteBuilder.Verify(
            b => b.AddTable(
                It.IsAny<List<System.Dynamic.ExpandoObject>>(),
                It.Is<Dictionary<string, string>>(m => m.ContainsKey("Identificacion"))),
            Times.Once);
    }
}
