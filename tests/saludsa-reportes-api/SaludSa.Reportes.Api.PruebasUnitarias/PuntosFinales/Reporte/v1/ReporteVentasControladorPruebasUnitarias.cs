using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Reportes.Api.PuntosFinales.Reporte.v1;
using Reportes.Api.Servicios;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Api.PruebasUnitarias.PuntosFinales.Reporte.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteVentasControlador"/>.
/// </summary>
public class ReporteVentasControladorPruebasUnitarias
{
    private static ReporteVentasControlador CrearControlador(
        ILoggerPort logger,
        ReporteCasosDeUsoAgrupados casosDeUso,
        IEjecutorExportacionReporteServicio ejecutorExportacion,
        IEjecutorConsultaReporteServicio ejecutorConsulta,
        IRegistradorAuditoriaExportacion registradorAuditoria,
        ExportService exportService)
    {
        var controlador = new ReporteVentasControlador(
            logger,
            casosDeUso,
            ejecutorExportacion,
            ejecutorConsulta,
            registradorAuditoria,
            exportService);
        controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        return controlador;
    }

    private static ExportService CrearExportServiceMinimo()
    {
        var config = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        var sp = services.BuildServiceProvider();
        return new ExportService(sp, config, null);
    }

    private static ReporteCasosDeUsoAgrupados CrearCasosDeUsoConMocks()
    {
        var mockLoggerPort = new Mock<ILoggerPort>();

        var mockVentaRepo = new Mock<IVentaRepositorio>();
        var mockTotalRepo = new Mock<ITotalRepositorio>();
        var mockCancelacionRepo = new Mock<ICancelacionRepositorio>();
        var mockCuotasRepo = new Mock<ICuotasCobradasRepositorio>();
        var mockDesempenoRepo = new Mock<IVentasDesempenoRepositorio>();
        var mockMovimientoRepo = new Mock<IMovimientoAgenciasRepositorio>();
        var mockSiniestrosRepo = new Mock<ISiniestrosRepositorio>();
        var mockDigitalizacionRepo = new Mock<IDigitalizacionRepositorio>();
        var mockRequerimientosRepo = new Mock<IRequerimientosRepositorio>();
        var mockAlertasRepo = new Mock<IAlertasRepositorio>();

        var ventas = new ReporteCasosDeUsoVentas(
            new ConsultarVentasCasoDeUso(mockVentaRepo.Object, NullLogger<ConsultarVentasCasoDeUso>.Instance),
            new ConsultarTotalesCasoDeUso(mockTotalRepo.Object, mockLoggerPort.Object),
            new ConsultarCancelacionesCasoDeUso(mockCancelacionRepo.Object, mockLoggerPort.Object));

        var desempeno = new ReporteCasosDeUsoDesempeno(
            new ObtenerFiltrosVentasDesempenoCasoDeUso(mockDesempenoRepo.Object, mockLoggerPort.Object),
            new ConsultarVentasDesempenoCasoDeUso(mockDesempenoRepo.Object, NullLogger<ConsultarVentasDesempenoCasoDeUso>.Instance));

        var cuotasCobradas = new ReporteCasosDeUsoCuotasCobradas(
            new ObtenerFiltrosCuotasCobradasCasoDeUso(mockCuotasRepo.Object, mockLoggerPort.Object),
            new ConsultarCuotasCobradasCasoDeUso(mockCuotasRepo.Object, mockLoggerPort.Object));

        var alertas = new ReporteCasosDeUsoAlertas(
            new ObtenerFiltrosAlertasCasoDeUso(mockAlertasRepo.Object, NullLogger<ObtenerFiltrosAlertasCasoDeUso>.Instance),
            new ConsultarAlertasReventasCasoDeUso(mockAlertasRepo.Object, NullLogger<ConsultarAlertasReventasCasoDeUso>.Instance),
            new ConsultarAlertasCancelacionesCuota01CasoDeUso(mockAlertasRepo.Object, NullLogger<ConsultarAlertasCancelacionesCuota01CasoDeUso>.Instance),
            new ConsultarAlertasCancelacionesVendedorCasoDeUso(mockAlertasRepo.Object, NullLogger<ConsultarAlertasCancelacionesVendedorCasoDeUso>.Instance),
            new ConsultarAlertasDevolucionesCasoDeUso(mockAlertasRepo.Object, NullLogger<ConsultarAlertasDevolucionesCasoDeUso>.Instance));

        var movimientoAgencias = new ReporteCasosDeUsoMovimientoAgencias(
            new ConsultarMovimientoAgenciasCasoDeUso(mockMovimientoRepo.Object, NullLogger<ConsultarMovimientoAgenciasCasoDeUso>.Instance));

        var siniestros = new ReporteCasosDeUsoSiniestros(
            new ConsultarSiniestrosCasoDeUso(mockSiniestrosRepo.Object, NullLogger<ConsultarSiniestrosCasoDeUso>.Instance));

        var digitalizacion = new ReporteCasosDeUsoDigitalizacion(
            new ConsultarDigitalizacionCasoDeUso(mockDigitalizacionRepo.Object));

        var requerimientos = new ReporteCasosDeUsoRequerimientos(
            new ConsultarRequerimientosCasoDeUso(mockRequerimientosRepo.Object));

        var operativos = new ReporteCasosDeUsoOperativos(ventas, desempeno, cuotasCobradas, alertas);
        var administrativos = new ReporteCasosDeUsoAdministrativos(movimientoAgencias, siniestros, digitalizacion, requerimientos);

        return new ReporteCasosDeUsoAgrupados(operativos, administrativos);
    }

    [Fact]
    public async Task ConsultarReporteVentas_ConRequestValido_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteVentasConsultaRequest>(),
                It.IsAny<Func<ReporteVentasConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteVentasItemDto>>>>(),
                "ventas",
                "Ventas",
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        var exportService = CrearExportServiceMinimo();

        var controlador = CrearControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService);

        var request = new ReporteVentasConsultaRequest("13/02/2024", "01/02/2024");

        var resultado = await controlador.ConsultarReporteVentas(request, 1, 25, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.IsAny<ReporteVentasConsultaRequest>(),
            It.IsAny<Func<ReporteVentasConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteVentasItemDto>>>>(),
            "ventas",
            "Ventas",
            1,
            25,
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
