using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Reportes.Api.PuntosFinales.Reporte.v1;
using SaludSa.Reportes.Api.PruebasUnitarias;
using Reportes.Api.Servicios;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text;
using System.Text.Json;

namespace SaludSa.Reportes.Api.PruebasUnitarias.PuntosFinales.Reporte.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteFacturacionExportacionControlador"/>.
/// </summary>
public class ReporteFacturacionExportacionControladorPruebasUnitarias
{
    private static ReporteFacturacionExportacionControlador CrearControlador(
        IExportarFacturacionDetalleLiquidacionServicio exportar,
        IObtenerDatosSponsorParaReporteServicio? sponsor = null)
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        mockRegistrador
            .Setup(r => r.GenerarNombreArchivoAsync(
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("DetalleLiquidacion_generada.xlsx");
        mockRegistrador
            .Setup(r => r.RegistrarAsync(It.IsAny<RegistrarAuditoriaExportacionRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var config = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        var exportService = new ExportService(services.BuildServiceProvider(), config, null);
        var mockSponsor = sponsor ?? new Mock<IObtenerDatosSponsorParaReporteServicio>().Object;
        var casosDeUso = ReporteCasosDeUsoAgrupadosFabricaParaPruebasApi.Crear();

        var controlador = new ReporteFacturacionExportacionControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService,
            exportar,
            mockSponsor);
        controlador.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        return controlador;
    }

    [Fact]
    public async Task ExportarDetalleLiquidacion_ConTipoExportacionNoExcel_DeberiaRetornarBadRequest()
    {
        var mockExport = new Mock<IExportarFacturacionDetalleLiquidacionServicio>();
        var controlador = CrearControlador(mockExport.Object);
        var filtros = JsonSerializer.SerializeToElement(new { });
        var request = new ExportarReporteRequest((ExportType)99, "r", "", filtros);

        var resultado = await controlador.ExportarDetalleLiquidacion(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mockExport.Verify(
            e => e.ExportarAsync(It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExportarDetalleLiquidacion_ConNombreArchivoSinExtensionXlsx_DeberiaRetornarBadRequest()
    {
        var mockExport = new Mock<IExportarFacturacionDetalleLiquidacionServicio>();
        var controlador = CrearControlador(mockExport.Object);
        var filtros = JsonSerializer.SerializeToElement(new { });
        var request = new ExportarReporteRequest(ExportType.Excel, "r", "informe.pdf", filtros);

        var resultado = await controlador.ExportarDetalleLiquidacion(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mockExport.Verify(
            e => e.ExportarAsync(It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExportarDetalleLiquidacion_ConParametrosValidos_DeberiaRetornarOk()
    {
        var mockExport = new Mock<IExportarFacturacionDetalleLiquidacionServicio>();
        mockExport
            .Setup(e => e.ExportarAsync(It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Encoding.UTF8.GetBytes("xlsx"), 3));

        var mockSponsor = new Mock<IObtenerDatosSponsorParaReporteServicio>();
        mockSponsor
            .Setup(s => s.ObtenerNombreYLogoAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(("Sponsor", (byte[]?)null));

        var controlador = CrearControlador(mockExport.Object, mockSponsor.Object);
        var filtros = JsonSerializer.SerializeToElement(new { fechaHasta = "31/12/2024" });
        var request = new ExportarReporteRequest(ExportType.Excel, "r", "", filtros);

        var resultado = await controlador.ExportarDetalleLiquidacion(request, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
    }
}
