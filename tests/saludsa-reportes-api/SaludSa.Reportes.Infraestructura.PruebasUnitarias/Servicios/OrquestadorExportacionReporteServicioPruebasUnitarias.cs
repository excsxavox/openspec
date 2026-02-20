using System.Text.Json;
using Moq;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="OrquestadorExportacionReporteServicio"/>.
/// </summary>
public class OrquestadorExportacionReporteServicioPruebasUnitarias
{
    private readonly Mock<IExportService> _mockExportService;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IRegistradorAuditoriaExportacion> _mockRegistradorAuditoria;
    private readonly Mock<IObtenerDatosSponsorParaReporteServicio> _mockObtenerDatosSponsor;
    private readonly OrquestadorExportacionReporteServicio _orquestador;

    public OrquestadorExportacionReporteServicioPruebasUnitarias()
    {
        _mockExportService = new Mock<IExportService>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockRegistradorAuditoria = new Mock<IRegistradorAuditoriaExportacion>();
        _mockRegistradorAuditoria
            .Setup(r => r.GenerarNombreArchivoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("RptVentas_General_usuario_20240204_1234.xlsx");

        _mockObtenerDatosSponsor = new Mock<IObtenerDatosSponsorParaReporteServicio>();
        _mockObtenerDatosSponsor
            .Setup(s => s.ObtenerNombreYLogoAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(((string?)null, (byte[]?)null));

        _orquestador = new OrquestadorExportacionReporteServicio(
            _mockExportService.Object,
            _mockLogger.Object,
            _mockRegistradorAuditoria.Object,
            _mockObtenerDatosSponsor.Object);
    }

    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        Assert.NotNull(_orquestador);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_ConTipoExportacionNoExcel_DeberiaRetornarErrorValidacion()
    {
        var request = new ExportarReporteRequest(
            (ExportType)99,
            "Ventas",
            "reporte.pdf",
            JsonSerializer.SerializeToElement(new { }),
            null,
            null);

        var resultado = await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        Assert.False(resultado.EsExitoso);
        Assert.True(resultado.EsErrorValidacion);
        Assert.Contains("Excel", resultado.ErrorMensaje ?? string.Empty);
        _mockExportService.Verify(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_ConNombreArchivoVacio_DeberiaUsarNombreGenerado()
    {
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Ventas",
            "",
            JsonSerializer.SerializeToElement(new { }),
            null,
            null);

        _mockExportService
            .Setup(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new byte[] { 1, 2, 3 }, 10));

        var resultado = await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        Assert.True(resultado.EsExitoso);
        _mockRegistradorAuditoria.Verify(r => r.GenerarNombreArchivoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_ConNombreArchivoSinExtensionXlsx_DeberiaRetornarErrorValidacion()
    {
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Ventas",
            "reporte.pdf",
            JsonSerializer.SerializeToElement(new { }),
            null,
            null);

        var resultado = await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        Assert.False(resultado.EsExitoso);
        Assert.True(resultado.EsErrorValidacion);
        Assert.Contains(".xlsx", resultado.ErrorMensaje ?? string.Empty);
        _mockExportService.Verify(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_ConRequestValido_DeberiaRetornarExito()
    {
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Ventas",
            "reporte.xlsx",
            JsonSerializer.SerializeToElement(new { }),
            null,
            null);

        var archivoEsperado = new byte[] { 1, 2, 3, 4, 5 };
        const int cantidadRegistros = 100;

        _mockExportService
            .Setup(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((archivoEsperado, cantidadRegistros));

        var resultado = await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(archivoEsperado, resultado.ArchivoBytes);
        Assert.Equal("RptVentas_General_usuario_20240204_1234.xlsx", resultado.NombreArchivo);
        Assert.Equal(cantidadRegistros, resultado.CantidadRegistros);
        Assert.Null(resultado.ErrorMensaje);
        _mockRegistradorAuditoria.Verify(r => r.GenerarNombreArchivoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_CuandoExportServiceLanzaArgumentException_DeberiaRetornarErrorValidacion()
    {
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Ventas",
            "reporte.xlsx",
            JsonSerializer.SerializeToElement(new { }),
            null,
            null);

        _mockExportService
            .Setup(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Filtro inválido"));

        var resultado = await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        Assert.False(resultado.EsExitoso);
        Assert.True(resultado.EsErrorValidacion);
        Assert.Equal("Filtro inválido", resultado.ErrorMensaje);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_CuandoExportServiceLanzaException_DeberiaRetornarError()
    {
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Ventas",
            "reporte.xlsx",
            JsonSerializer.SerializeToElement(new { }),
            null,
            null);

        _mockExportService
            .Setup(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        Assert.False(resultado.EsExitoso);
        Assert.False(resultado.EsErrorValidacion);
        Assert.Equal("Error de conexión", resultado.ErrorMensaje);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_ConSponsorIdEnRequest_DeberiaPasarSponsorIdAObtenerDatosSponsor()
    {
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Ventas",
            "",
            JsonSerializer.SerializeToElement(new { }),
            "sponsor-abc-123",
            null);

        _mockObtenerDatosSponsor
            .Setup(s => s.ObtenerNombreYLogoAsync("sponsor-abc-123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(("MiSponsor", (byte[]?)null));

        _mockExportService
            .Setup(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new byte[] { 1 }, 5));

        await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        _mockObtenerDatosSponsor.Verify(
            s => s.ObtenerNombreYLogoAsync("sponsor-abc-123", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_ConSponsorsArrayNumeroEnFiltros_DeberiaExtraerPrimerSponsor()
    {
        var filtros = JsonSerializer.SerializeToElement(new { sponsors = new[] { 42 } });
        var request = new ExportarReporteRequest(ExportType.Excel, "Ventas", "", filtros, null, null);

        _mockExportService
            .Setup(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new byte[] { 1 }, 1));

        await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        _mockObtenerDatosSponsor.Verify(
            s => s.ObtenerNombreYLogoAsync("42", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_ConSponsorsArrayStringEnFiltros_DeberiaExtraerPrimerSponsor()
    {
        var filtros = JsonSerializer.SerializeToElement(new { sponsors = new[] { "sponsor-guia" } });
        var request = new ExportarReporteRequest(ExportType.Excel, "Ventas", "", filtros, null, null);

        _mockExportService
            .Setup(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new byte[] { 1 }, 1));

        await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        _mockObtenerDatosSponsor.Verify(
            s => s.ObtenerNombreYLogoAsync("sponsor-guia", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_ConSponsorIdEnFiltros_DeberiaExtraerSponsorId()
    {
        var filtros = JsonSerializer.SerializeToElement(new { sponsorId = "filtro-sponsor-99" });
        var request = new ExportarReporteRequest(ExportType.Excel, "Ventas", "", filtros, null, null);

        _mockExportService
            .Setup(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new byte[] { 1 }, 1));

        await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        _mockObtenerDatosSponsor.Verify(
            s => s.ObtenerNombreYLogoAsync("filtro-sponsor-99", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarExportacionAsync_ConFiltrosNoObjeto_DeberiaPasarNullAObtenerDatosSponsor()
    {
        var filtrosArray = JsonSerializer.SerializeToElement(Array.Empty<object>());
        var request = new ExportarReporteRequest(ExportType.Excel, "Ventas", "", filtrosArray, null, null);

        _mockExportService
            .Setup(e => e.ExportAsync<object, object>(It.IsAny<TipoReporte>(), It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new byte[] { 1 }, 1));

        await _orquestador.EjecutarExportacionAsync<object, object>(
            request,
            TipoReporte.Ventas,
            "Ventas",
            "Ventas",
            CancellationToken.None);

        _mockObtenerDatosSponsor.Verify(
            s => s.ObtenerNombreYLogoAsync(null, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public void Constructor_ConExportServiceNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new OrquestadorExportacionReporteServicio(
                null!,
                _mockLogger.Object,
                _mockRegistradorAuditoria.Object,
                _mockObtenerDatosSponsor.Object));
        Assert.Equal("exportService", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new OrquestadorExportacionReporteServicio(
                _mockExportService.Object,
                null!,
                _mockRegistradorAuditoria.Object,
                _mockObtenerDatosSponsor.Object));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConRegistradorAuditoriaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new OrquestadorExportacionReporteServicio(
                _mockExportService.Object,
                _mockLogger.Object,
                null!,
                _mockObtenerDatosSponsor.Object));
        Assert.Equal("registradorAuditoria", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerDatosSponsorNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new OrquestadorExportacionReporteServicio(
                _mockExportService.Object,
                _mockLogger.Object,
                _mockRegistradorAuditoria.Object,
                null!));
        Assert.Equal("obtenerDatosSponsor", ex.ParamName);
    }
}
