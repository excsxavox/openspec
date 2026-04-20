using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Reportes.Api.PuntosFinales.Reporte.v2;
using SaludSa.Reportes.Api.PruebasUnitarias;
using Reportes.Api.Servicios;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text;
using System.Text.Json;

namespace SaludSa.Reportes.Api.PruebasUnitarias.PuntosFinales.Reporte.v2;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteIncentivosExportacionV2Controlador"/>.
/// </summary>
public class ReporteIncentivosExportacionV2ControladorPruebasUnitarias
{
    private static readonly IReadOnlyList<PerfilIncentivoExportacionEntrada> PerfilesPruebaExportacion =
        new List<PerfilIncentivoExportacionEntrada>
        {
            new()
            {
                IdPerfil = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
                CodigoPerfil = "VENDEDOR"
            }
        };

    private static ReporteIncentivosExportacionV2Controlador CrearControlador(
        IExportarResumenIncentivosPuntosServicio resumen,
        IExportarDetalleIncentivosPuntosServicio detalle)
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
            .ReturnsAsync("incentivos_export.xlsx");
        mockRegistrador
            .Setup(r => r.RegistrarAsync(It.IsAny<RegistrarAuditoriaExportacionRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var config = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        var exportService = new ExportService(services.BuildServiceProvider(), config, null);
        var casosDeUso = ReporteCasosDeUsoAgrupadosFabricaParaPruebasApi.Crear();

        var controlador = new ReporteIncentivosExportacionV2Controlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService,
            resumen,
            detalle);
        controlador.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        return controlador;
    }

    [Fact]
    public async Task ExportarResumenIncentivosPuntos_ConTipoExportacionNoExcel_DeberiaRetornarBadRequest()
    {
        var mockResumen = new Mock<IExportarResumenIncentivosPuntosServicio>();
        var mockDetalle = new Mock<IExportarDetalleIncentivosPuntosServicio>();
        var controlador = CrearControlador(mockResumen.Object, mockDetalle.Object);
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?> { ["companiaId"] = "1" });
        var request = new ExportarReporteRequest((ExportType)42, "r", "", filtros);

        var resultado = await controlador.ExportarResumenIncentivosPuntos(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mockResumen.Verify(
            s => s.ExportarAsync(It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExportarDetalleIncentivosPuntos_ConExtensionInvalida_DeberiaRetornarBadRequest()
    {
        var mockResumen = new Mock<IExportarResumenIncentivosPuntosServicio>();
        var mockDetalle = new Mock<IExportarDetalleIncentivosPuntosServicio>();
        var controlador = CrearControlador(mockResumen.Object, mockDetalle.Object);
        var filtros = JsonSerializer.SerializeToElement(new { });
        var request = new ExportarReporteRequest(ExportType.Excel, "r", "archivo.doc", filtros);

        var resultado = await controlador.ExportarDetalleIncentivosPuntos(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        mockDetalle.Verify(
            s => s.ExportarAsync(It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExportarResumenIncentivosPuntos_ConEjecucionExitosa_DeberiaRetornarOk()
    {
        var mockResumen = new Mock<IExportarResumenIncentivosPuntosServicio>();
        mockResumen
            .Setup(s => s.ExportarAsync(It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Encoding.UTF8.GetBytes("x"), 1));

        var mockDetalle = new Mock<IExportarDetalleIncentivosPuntosServicio>();
        var controlador = CrearControlador(mockResumen.Object, mockDetalle.Object);
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?> { ["companiaId"] = "1" });
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "r",
            "",
            filtros,
            null,
            null,
            PerfilesPruebaExportacion);

        var resultado = await controlador.ExportarResumenIncentivosPuntos(request, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }
}
