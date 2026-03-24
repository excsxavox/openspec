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
/// Pruebas unitarias para <see cref="ReporteOperativoControlador"/>.
/// </summary>
public class ReporteOperativoControladorPruebasUnitarias
{
    private static ReporteOperativoControlador CrearControlador(
        ILoggerPort logger,
        ReporteCasosDeUsoAgrupados casosDeUso,
        IEjecutorExportacionReporteServicio ejecutorExportacion,
        IEjecutorConsultaReporteServicio ejecutorConsulta,
        IRegistradorAuditoriaExportacion registradorAuditoria,
        ExportService exportService,
        IExportarReporteLiquidacionCompletoServicio? exportarReporteLiquidacionCompleto = null)
    {
        var mockObtenerDatosSponsor = new Mock<IObtenerDatosSponsorParaReporteServicio>();
        mockObtenerDatosSponsor
            .Setup(s => s.ObtenerNombreYLogoAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, (byte[]?)null));

        var mockExportarLiquidacionCompleto = exportarReporteLiquidacionCompleto ?? new Mock<IExportarReporteLiquidacionCompletoServicio>().Object;

        var controlador = new ReporteOperativoControlador(
            logger,
            casosDeUso,
            ejecutorExportacion,
            ejecutorConsulta,
            registradorAuditoria,
            exportService,
            mockObtenerDatosSponsor.Object,
            mockExportarLiquidacionCompleto);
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

        var mockAlertasRepo = new Mock<IAlertasRepositorio>();
        mockAlertasRepo.Setup(r => r.ObtenerFiltrosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReporteAlertasFiltrosDto([], [], [], [], []));

        var mockVentaRepo = new Mock<IVentaRepositorio>();
        var mockTotalRepo = new Mock<ITotalRepositorio>();
        var mockCancelacionRepo = new Mock<ICancelacionRepositorio>();
        var mockCuotasRepo = new Mock<ICuotasCobradasRepositorio>();
        var mockDesempenoRepo = new Mock<IVentasDesempenoRepositorio>();
        var mockMovimientoRepo = new Mock<IMovimientoAgenciasRepositorio>();
        mockMovimientoRepo.Setup(r => r.ConsultarMovimientoAgenciasAsync(It.IsAny<ReporteMovimientoAgenciasConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteMovimientoAgenciasItemDto>(), 0));
        var mockSiniestrosRepo = new Mock<ISiniestrosRepositorio>();
        mockSiniestrosRepo.Setup(r => r.ConsultarSiniestrosAsync(It.IsAny<ReporteSiniestrosConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteSiniestrosItemDto>(), 0));
        var mockDigitalizacionRepo = new Mock<IDigitalizacionRepositorio>();

        var mockDetallePagosRepo = new Mock<IDetallePagosRepositorio>();
        var ventas = new ReporteCasosDeUsoVentas(
            new ConsultarVentasCasoDeUso(mockVentaRepo.Object),
            new ConsultarTotalesCasoDeUso(mockTotalRepo.Object, mockLoggerPort.Object),
            new ConsultarCancelacionesCasoDeUso(mockCancelacionRepo.Object, mockLoggerPort.Object),
            new ConsultarDetallePagosCasoDeUso(mockDetallePagosRepo.Object, mockLoggerPort.Object),
            new ConsultarTotalesDetallePagosCasoDeUso(mockDetallePagosRepo.Object, mockLoggerPort.Object),
            new ConsultarDetallePagosGrupalesCasoDeUso(mockDetallePagosRepo.Object, mockLoggerPort.Object));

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

        var mockRequerimientosRepo = new Mock<IRequerimientosRepositorio>();
        var requerimientos = new ReporteCasosDeUsoRequerimientos(
            new ConsultarRequerimientosCasoDeUso(mockRequerimientosRepo.Object));

        var mockLiquidacionResumenRepo = new Mock<ILiquidacionResumenRepositorio>();
        mockLiquidacionResumenRepo
            .Setup(r => r.ConsultarLiquidacionResumenAsync(It.IsAny<ReporteLiquidacionResumenConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteLiquidacionResumenItemDto>(), 0));
        mockLiquidacionResumenRepo
            .Setup(r => r.ConsultarLiquidacionResumenParaExportarAsync(It.IsAny<ReporteLiquidacionResumenExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteLiquidacionResumenItemDto>());
        var liquidacionResumen = new ReporteCasosDeUsoLiquidacionResumen(
            new ConsultarLiquidacionResumenCasoDeUso(mockLiquidacionResumenRepo.Object, mockLoggerPort.Object));

        var mockLiquidacionMensualProductoRepo = new Mock<ILiquidacionMensualProductoRepositorio>();
        mockLiquidacionMensualProductoRepo
            .Setup(r => r.ConsultarLiquidacionMensualProductoAsync(It.IsAny<ReporteLiquidacionMensualProductoConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteLiquidacionMensualProductoItemDto>(), 0));
        mockLiquidacionMensualProductoRepo
            .Setup(r => r.ConsultarLiquidacionMensualProductoParaExportarAsync(It.IsAny<ReporteLiquidacionMensualProductoExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteLiquidacionMensualProductoItemDto>());
        var liquidacionMensualProducto = new ReporteCasosDeUsoLiquidacionMensualProducto(
            new ConsultarLiquidacionMensualProductoCasoDeUso(mockLiquidacionMensualProductoRepo.Object, mockLoggerPort.Object));

        var mockLiquidacionDistribucionPrimasRepo = new Mock<ILiquidacionDistribucionPrimasRepositorio>();
        mockLiquidacionDistribucionPrimasRepo
            .Setup(r => r.ConsultarLiquidacionDistribucionPrimasAsync(It.IsAny<ReporteLiquidacionDistribucionPrimasConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteLiquidacionDistribucionPrimasItemDto>(), 0));
        mockLiquidacionDistribucionPrimasRepo
            .Setup(r => r.ConsultarLiquidacionDistribucionPrimasParaExportarAsync(It.IsAny<ReporteLiquidacionDistribucionPrimasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteLiquidacionDistribucionPrimasItemDto>());
        var liquidacionDistribucionPrimas = new ReporteCasosDeUsoLiquidacionDistribucionPrimas(
            new ConsultarLiquidacionDistribucionPrimasCasoDeUso(mockLiquidacionDistribucionPrimasRepo.Object, mockLoggerPort.Object));

        var mockLiquidacionTotalesCabeceraRepo = new Mock<ILiquidacionTotalesCabeceraRepositorio>();
        mockLiquidacionTotalesCabeceraRepo
            .Setup(r => r.ConsultarLiquidacionTotalesCabeceraAsync(It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<LiquidacionTotalesCabeceraItemDto>(), 0));
        mockLiquidacionTotalesCabeceraRepo
            .Setup(r => r.ConsultarLiquidacionTotalesCabeceraParaExportarAsync(It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LiquidacionTotalesCabeceraItemDto>());
        var liquidacionTotalesCabecera = new ReporteCasosDeUsoLiquidacionTotalesCabecera(
            new ConsultarLiquidacionTotalesCabeceraCasoDeUso(mockLiquidacionTotalesCabeceraRepo.Object, mockLoggerPort.Object));

        var mockPrimerPagoDesgloseRepo = new Mock<ILiquidacionPagosMensualesPrimerPagoDesgloseRepositorio>();
        mockPrimerPagoDesgloseRepo
            .Setup(r => r.ConsultarPagosMensualesPrimerPagoDesgloseAsync(It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto>(), 0));
        mockPrimerPagoDesgloseRepo
            .Setup(r => r.ConsultarPagosMensualesPrimerPagoDesgloseParaExportarAsync(It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto>());
        var pagosMensualesPrimerPagoDesglose = new ReporteCasosDeUsoPagosMensualesPrimerPagoDesglose(
            new ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso(mockPrimerPagoDesgloseRepo.Object, mockLoggerPort.Object));

        var mockSegundoPagoDesgloseRepo = new Mock<ILiquidacionPagosMensualesSegundoPagoDesgloseRepositorio>();
        mockSegundoPagoDesgloseRepo
            .Setup(r => r.ConsultarPagosMensualesSegundoPagoDesgloseAsync(It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto>(), 0));
        mockSegundoPagoDesgloseRepo
            .Setup(r => r.ConsultarPagosMensualesSegundoPagoDesgloseParaExportarAsync(It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto>());
        var pagosMensualesSegundoPagoDesglose = new ReporteCasosDeUsoPagosMensualesSegundoPagoDesglose(
            new ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso(mockSegundoPagoDesgloseRepo.Object, mockLoggerPort.Object));

        var mockCobrosNoRealizadosRepo = new Mock<ILiquidacionCobrosNoRealizadosDesgloceRepositorio>();
        mockCobrosNoRealizadosRepo
            .Setup(r => r.ConsultarCobrosNoRealizadosDesgloceAsync(It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<LiquidacionCobrosNoRealizadosDesgloceItemDto>(), 0));
        mockCobrosNoRealizadosRepo
            .Setup(r => r.ConsultarCobrosNoRealizadosDesgloceParaExportarAsync(It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LiquidacionCobrosNoRealizadosDesgloceItemDto>());
        var cobrosNoRealizadosDesgloce = new ReporteCasosDeUsoCobrosNoRealizadosDesgloce(
            new ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso(mockCobrosNoRealizadosRepo.Object, mockLoggerPort.Object));

        var mockCabeceraSubDetalleDiarioRepo = new Mock<ILiquidacionCabeceraSubDetalleDiarioRepositorio>();
        mockCabeceraSubDetalleDiarioRepo
            .Setup(r => r.ConsultarCabeceraSubDetalleDiarioAsync(It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<LiquidacionCabeceraSubDetalleDiarioItemDto>(), 0));
        mockCabeceraSubDetalleDiarioRepo
            .Setup(r => r.ConsultarCabeceraSubDetalleDiarioParaExportarAsync(It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LiquidacionCabeceraSubDetalleDiarioItemDto>());
        var cabeceraSubDetalleDiario = new ReporteCasosDeUsoLiquidacionCabeceraSubDetalleDiario(
            new ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso(mockCabeceraSubDetalleDiarioRepo.Object, mockLoggerPort.Object));

        var mockTarifaComponentesRepo = new Mock<ITarifaPlanProductoComponentesPrimasRepositorio>();
        mockTarifaComponentesRepo
            .Setup(r => r.ConsultarAsync(It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<TarifaPlanProductoComponentesPrimasItemDto>(), 0));
        mockTarifaComponentesRepo
            .Setup(r => r.ConsultarParaExportarAsync(It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TarifaPlanProductoComponentesPrimasItemDto>());
        var tarifaPlanProductoComponentesPrimas = new ReporteCasosDeUsoTarifaPlanProductoComponentesPrimas(
            new ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso(mockTarifaComponentesRepo.Object, mockLoggerPort.Object));

        var mockLiquidacionTotalesPrimaRepo = new Mock<ILiquidacionTotalesPrimaRepositorio>();
        mockLiquidacionTotalesPrimaRepo
            .Setup(r => r.ConsultarLiquidacionTotalesPrimaAsync(It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<LiquidacionTotalesPrimaItemDto>(), 0));
        mockLiquidacionTotalesPrimaRepo
            .Setup(r => r.ConsultarLiquidacionTotalesPrimaParaExportarAsync(It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LiquidacionTotalesPrimaItemDto>());
        var liquidacionTotalesPrima = new ReporteCasosDeUsoLiquidacionTotalesPrima(
            new ConsultarLiquidacionTotalesPrimaCasoDeUso(mockLiquidacionTotalesPrimaRepo.Object, mockLoggerPort.Object));

        var facturacion = new ReporteCasosDeUsoFacturacion(
            liquidacionTotalesCabecera,
            pagosMensualesPrimerPagoDesglose,
            pagosMensualesSegundoPagoDesglose,
            cobrosNoRealizadosDesgloce,
            cabeceraSubDetalleDiario,
            tarifaPlanProductoComponentesPrimas,
            liquidacionTotalesPrima);

        var operativos = new ReporteCasosDeUsoOperativos(ventas, desempeno, cuotasCobradas, alertas);
        var administrativos = new ReporteCasosDeUsoAdministrativos(
            movimientoAgencias,
            siniestros,
            digitalizacion,
            requerimientos,
            liquidacionResumen,
            liquidacionMensualProducto,
            liquidacionDistribucionPrimas,
            liquidacionTotalesCabecera);

        return new ReporteCasosDeUsoAgrupados(operativos, administrativos, facturacion);
    }

    #region ObtenerFiltrosAlertas

    [Fact]
    public async Task ObtenerFiltrosAlertas_ConRepositorioValido_DeberiaRetornarOkConFiltros()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        var exportService = CrearExportServiceMinimo();

        var controlador = CrearControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService);

        var resultado = await controlador.ObtenerFiltrosAlertas(CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task ObtenerFiltrosAlertas_CuandoRepositorioLanzaExcepcion_DeberiaRetornarInternalServerError()
    {
        var mockAlertasRepo = new Mock<IAlertasRepositorio>();
        mockAlertasRepo.Setup(r => r.ObtenerFiltrosAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));
        var mockLoggerPort = new Mock<ILoggerPort>();
        var mockVentaRepo = new Mock<IVentaRepositorio>();
        var mockTotalRepo = new Mock<ITotalRepositorio>();
        var mockCancelacionRepo = new Mock<ICancelacionRepositorio>();
        var mockCuotasRepo = new Mock<ICuotasCobradasRepositorio>();
        var mockDesempenoRepo = new Mock<IVentasDesempenoRepositorio>();
        var mockMovimientoRepo = new Mock<IMovimientoAgenciasRepositorio>();
        var mockSiniestrosRepo = new Mock<ISiniestrosRepositorio>();
        var mockDigitalizacionRepo = new Mock<IDigitalizacionRepositorio>();

        var alertas = new ReporteCasosDeUsoAlertas(
            new ObtenerFiltrosAlertasCasoDeUso(mockAlertasRepo.Object, NullLogger<ObtenerFiltrosAlertasCasoDeUso>.Instance),
            new ConsultarAlertasReventasCasoDeUso(mockAlertasRepo.Object, NullLogger<ConsultarAlertasReventasCasoDeUso>.Instance),
            new ConsultarAlertasCancelacionesCuota01CasoDeUso(mockAlertasRepo.Object, NullLogger<ConsultarAlertasCancelacionesCuota01CasoDeUso>.Instance),
            new ConsultarAlertasCancelacionesVendedorCasoDeUso(mockAlertasRepo.Object, NullLogger<ConsultarAlertasCancelacionesVendedorCasoDeUso>.Instance),
            new ConsultarAlertasDevolucionesCasoDeUso(mockAlertasRepo.Object, NullLogger<ConsultarAlertasDevolucionesCasoDeUso>.Instance));

        var mockLogger = new Mock<ILoggerPort>();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();

        var mockDetallePagosRepo = new Mock<IDetallePagosRepositorio>();
        var ventas = new ReporteCasosDeUsoVentas(
            new ConsultarVentasCasoDeUso(mockVentaRepo.Object),
            new ConsultarTotalesCasoDeUso(mockTotalRepo.Object, mockLoggerPort.Object),
            new ConsultarCancelacionesCasoDeUso(mockCancelacionRepo.Object, mockLoggerPort.Object),
            new ConsultarDetallePagosCasoDeUso(mockDetallePagosRepo.Object, mockLoggerPort.Object),
            new ConsultarTotalesDetallePagosCasoDeUso(mockDetallePagosRepo.Object, mockLoggerPort.Object),
            new ConsultarDetallePagosGrupalesCasoDeUso(mockDetallePagosRepo.Object, mockLoggerPort.Object));
        var desempeno = new ReporteCasosDeUsoDesempeno(
            new ObtenerFiltrosVentasDesempenoCasoDeUso(mockDesempenoRepo.Object, mockLoggerPort.Object),
            new ConsultarVentasDesempenoCasoDeUso(mockDesempenoRepo.Object, NullLogger<ConsultarVentasDesempenoCasoDeUso>.Instance));
        var cuotasCobradas = new ReporteCasosDeUsoCuotasCobradas(
            new ObtenerFiltrosCuotasCobradasCasoDeUso(mockCuotasRepo.Object, mockLoggerPort.Object),
            new ConsultarCuotasCobradasCasoDeUso(mockCuotasRepo.Object, mockLoggerPort.Object));
        var movimientoAgencias = new ReporteCasosDeUsoMovimientoAgencias(
            new ConsultarMovimientoAgenciasCasoDeUso(mockMovimientoRepo.Object, NullLogger<ConsultarMovimientoAgenciasCasoDeUso>.Instance));
        var siniestros = new ReporteCasosDeUsoSiniestros(
            new ConsultarSiniestrosCasoDeUso(mockSiniestrosRepo.Object, NullLogger<ConsultarSiniestrosCasoDeUso>.Instance));

        var digitalizacion = new ReporteCasosDeUsoDigitalizacion(
            new ConsultarDigitalizacionCasoDeUso(mockDigitalizacionRepo.Object));

        var mockRequerimientosRepo = new Mock<IRequerimientosRepositorio>();
        var requerimientos = new ReporteCasosDeUsoRequerimientos(
            new ConsultarRequerimientosCasoDeUso(mockRequerimientosRepo.Object));

        var mockLiquidacionResumenRepo = new Mock<ILiquidacionResumenRepositorio>();
        var liquidacionResumen = new ReporteCasosDeUsoLiquidacionResumen(
            new ConsultarLiquidacionResumenCasoDeUso(mockLiquidacionResumenRepo.Object, mockLoggerPort.Object));
        var mockLiquidacionMensualProductoRepo = new Mock<ILiquidacionMensualProductoRepositorio>();
        var liquidacionMensualProducto = new ReporteCasosDeUsoLiquidacionMensualProducto(
            new ConsultarLiquidacionMensualProductoCasoDeUso(mockLiquidacionMensualProductoRepo.Object, mockLoggerPort.Object));
        var mockLiquidacionDistribucionPrimasRepo = new Mock<ILiquidacionDistribucionPrimasRepositorio>();
        var liquidacionDistribucionPrimas = new ReporteCasosDeUsoLiquidacionDistribucionPrimas(
            new ConsultarLiquidacionDistribucionPrimasCasoDeUso(mockLiquidacionDistribucionPrimasRepo.Object, mockLoggerPort.Object));

        var mockLiquidacionTotalesCabeceraRepoEx = new Mock<ILiquidacionTotalesCabeceraRepositorio>();
        var liquidacionTotalesCabeceraEx = new ReporteCasosDeUsoLiquidacionTotalesCabecera(
            new ConsultarLiquidacionTotalesCabeceraCasoDeUso(mockLiquidacionTotalesCabeceraRepoEx.Object, mockLoggerPort.Object));
        var mockPrimerEx = new Mock<ILiquidacionPagosMensualesPrimerPagoDesgloseRepositorio>();
        var pagosPrimerEx = new ReporteCasosDeUsoPagosMensualesPrimerPagoDesglose(
            new ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso(mockPrimerEx.Object, mockLoggerPort.Object));
        var mockSegundoEx = new Mock<ILiquidacionPagosMensualesSegundoPagoDesgloseRepositorio>();
        var pagosSegundoEx = new ReporteCasosDeUsoPagosMensualesSegundoPagoDesglose(
            new ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso(mockSegundoEx.Object, mockLoggerPort.Object));
        var mockCobrosEx = new Mock<ILiquidacionCobrosNoRealizadosDesgloceRepositorio>();
        var cobrosEx = new ReporteCasosDeUsoCobrosNoRealizadosDesgloce(
            new ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso(mockCobrosEx.Object, mockLoggerPort.Object));
        var mockCabeceraSubDetEx = new Mock<ILiquidacionCabeceraSubDetalleDiarioRepositorio>();
        var cabeceraSubDetEx = new ReporteCasosDeUsoLiquidacionCabeceraSubDetalleDiario(
            new ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso(mockCabeceraSubDetEx.Object, mockLoggerPort.Object));
        var mockTarifaCompEx = new Mock<ITarifaPlanProductoComponentesPrimasRepositorio>();
        var tarifaCompEx = new ReporteCasosDeUsoTarifaPlanProductoComponentesPrimas(
            new ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso(mockTarifaCompEx.Object, mockLoggerPort.Object));
        var mockLiquidacionTotalesPrimaRepoEx = new Mock<ILiquidacionTotalesPrimaRepositorio>();
        var liquidacionTotalesPrimaEx = new ReporteCasosDeUsoLiquidacionTotalesPrima(
            new ConsultarLiquidacionTotalesPrimaCasoDeUso(mockLiquidacionTotalesPrimaRepoEx.Object, mockLoggerPort.Object));
        var facturacionEx = new ReporteCasosDeUsoFacturacion(
            liquidacionTotalesCabeceraEx, pagosPrimerEx, pagosSegundoEx, cobrosEx, cabeceraSubDetEx, tarifaCompEx, liquidacionTotalesPrimaEx);

        var operativos = new ReporteCasosDeUsoOperativos(ventas, desempeno, cuotasCobradas, alertas);
        var administrativos = new ReporteCasosDeUsoAdministrativos(
            movimientoAgencias,
            siniestros,
            digitalizacion,
            requerimientos,
            liquidacionResumen,
            liquidacionMensualProducto,
            liquidacionDistribucionPrimas,
            liquidacionTotalesCabeceraEx);

        var casosDeUso = new ReporteCasosDeUsoAgrupados(operativos, administrativos, facturacionEx);

        var exportService = CrearExportServiceMinimo();

        var controlador = CrearControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService);

        var resultado = await controlador.ObtenerFiltrosAlertas(CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
        mockLogger.Verify(l => l.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    #endregion

    #region ConsultarReporteMovimientoAgencias

    [Fact]
    public async Task ConsultarReporteMovimientoAgencias_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteMovimientoAgenciasConsultaRequest>(),
                It.IsAny<Func<ReporteMovimientoAgenciasConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteMovimientoAgenciasItemDto>>>>(),
                "movimiento de agencias",
                "MovimientoAgencias",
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

        var request = new ReporteMovimientoAgenciasConsultaRequest("31/12/2024", ["sponsor1"]);

        var resultado = await controlador.ConsultarReporteMovimientoAgencias(request, 1, 10, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.IsAny<ReporteMovimientoAgenciasConsultaRequest>(),
            It.IsAny<Func<ReporteMovimientoAgenciasConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteMovimientoAgenciasItemDto>>>>(),
            "movimiento de agencias",
            "MovimientoAgencias",
            1,
            10,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ConsultarReporteSiniestros

    [Fact]
    public async Task ConsultarReporteSiniestros_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteSiniestrosConsultaRequest>(),
                It.IsAny<Func<ReporteSiniestrosConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteSiniestrosItemDto>>>>(),
                "Reporte de Siniestros",
                "Siniestros",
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

        var request = new ReporteSiniestrosConsultaRequest("31/12/2024");

        var resultado = await controlador.ConsultarReporteSiniestros(request, 1, 10, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.IsAny<ReporteSiniestrosConsultaRequest>(),
            It.IsAny<Func<ReporteSiniestrosConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteSiniestrosItemDto>>>>(),
            "Reporte de Siniestros",
            "Siniestros",
            1,
            10,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ExportarReporteMovimientoAgencias

    [Fact]
    public async Task ExportarReporteMovimientoAgencias_DeberiaDelegarAEjecutorExportacion()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var respuestaEsperada = new FileContentResult([1, 2, 3], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        mockEjecutorExport.Setup(e => e.EjecutarAsync<ReporteMovimientoAgenciasExportarRequest, ReporteMovimientoAgenciasItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.MovimientoAgencias,
                "Movimiento de Agencias",
                "MovimientoAgencias",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        mockRegistrador.Setup(r => r.GenerarNombreArchivoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>())).ReturnsAsync("reporte.xlsx");
        var exportService = CrearExportServiceMinimo();

        var controlador = CrearControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService);

        var request = new ExportarReporteRequest(ExportType.Excel, "Movimiento Agencias", "reporte.xlsx", JsonSerializer.SerializeToElement(new { }));

        var resultado = await controlador.ExportarReporteMovimientoAgencias(request, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorExport.Verify(e => e.EjecutarAsync<ReporteMovimientoAgenciasExportarRequest, ReporteMovimientoAgenciasItemDto>(
            It.IsAny<ExportarReporteRequest>(),
            TipoReporte.MovimientoAgencias,
            "Movimiento de Agencias",
            "MovimientoAgencias",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ExportarReporteSiniestros

    [Fact]
    public async Task ExportarReporteSiniestros_DeberiaDelegarAEjecutorExportacion()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var respuestaEsperada = new FileContentResult([1, 2, 3], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        mockEjecutorExport.Setup(e => e.EjecutarAsync<ReporteSiniestrosExportarRequest, ReporteSiniestrosItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.Siniestros,
                "Reporte de Siniestros",
                "Siniestros",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        mockRegistrador.Setup(r => r.GenerarNombreArchivoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>())).ReturnsAsync("reporte.xlsx");
        var exportService = CrearExportServiceMinimo();

        var controlador = CrearControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService);

        var request = new ExportarReporteRequest(ExportType.Excel, "Siniestros", "reporte.xlsx", JsonSerializer.SerializeToElement(new { }));

        var resultado = await controlador.ExportarReporteSiniestros(request, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorExport.Verify(e => e.EjecutarAsync<ReporteSiniestrosExportarRequest, ReporteSiniestrosItemDto>(
            It.IsAny<ExportarReporteRequest>(),
            TipoReporte.Siniestros,
            "Reporte de Siniestros",
            "Siniestros",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ConsultarReporteAlertasUnificado

    [Fact]
    public async Task ConsultarReporteAlertasUnificado_ConRequestNull_DeberiaRetornarBadRequest()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        var exportService = CrearExportServiceMinimo();

        var controlador = CrearControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService);

        var resultado = await controlador.ConsultarReporteAlertasUnificado(null!, null, null, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        mockRegistrador.Verify(r => r.RegistrarConsultaAsync("Alertas", null, null, null, "ValidacionFallida", "El request es requerido", It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ConsultarReporteRequerimientos

    [Fact]
    public async Task ConsultarReporteRequerimientos_ConRequestValido_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new RespuestaApi<DatosPaginados<ReporteRequerimientosItemDto>>(
            new DatosPaginados<ReporteRequerimientosItemDto>(
                new List<ReporteRequerimientosItemDto>(), 
                new InformacionPaginacion(0, 1, 25, 0)),
            200,
            "Consulta exitosa"));
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteRequerimientosConsultaRequest>(),
                It.IsAny<Func<ReporteRequerimientosConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteRequerimientosItemDto>>>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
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

        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var resultado = await controlador.ConsultarReporteRequerimientos(request, 1, 25, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.IsAny<ReporteRequerimientosConsultaRequest>(),
            It.IsAny<Func<ReporteRequerimientosConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteRequerimientosItemDto>>>>(),
            "requerimientos",
            "Requerimientos",
            It.IsAny<int?>(),
            It.IsAny<int?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarReporteRequerimientos_ConTitularSinFechas_DeberiaRetornarOk()
    {
        // Arrange
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new RespuestaApi<DatosPaginados<ReporteRequerimientosItemDto>>(
            new DatosPaginados<ReporteRequerimientosItemDto>(
                new List<ReporteRequerimientosItemDto>(), 
                new InformacionPaginacion(0, 1, 25, 0)),
            200,
            "Consulta exitosa"));
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.Is<ReporteRequerimientosConsultaRequest>(req => req.Usuario == "1712345678" && req.FechaHasta == null),
                It.IsAny<Func<ReporteRequerimientosConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteRequerimientosItemDto>>>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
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

        var request = new ReporteRequerimientosConsultaRequest(
            Usuario: "1712345678",
            TipoUsuario: "identificacion"
            // FechaHasta y FechaDesde omitidos
        );

        // Act
        var resultado = await controlador.ConsultarReporteRequerimientos(request, 1, 25, CancellationToken.None);

        // Assert
        Assert.Same(respuestaEsperada, resultado);
    }

    #endregion

    #region ExportarReporteRequerimientos

    [Fact]
    public async Task ExportarReporteRequerimientos_DeberiaDelegarAEjecutorExportacion()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var respuestaEsperada = new FileContentResult([1, 2, 3], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        mockEjecutorExport.Setup(e => e.EjecutarAsync<ReporteRequerimientosExportarRequest, ReporteRequerimientosItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.Requerimientos,
                "Reporte de Requerimientos",
                "Requerimientos",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        mockRegistrador.Setup(r => r.GenerarNombreArchivoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>())).ReturnsAsync("reporte.xlsx");
        var exportService = CrearExportServiceMinimo();

        var controlador = CrearControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService);

        var request = new ExportarReporteRequest(ExportType.Excel, "Requerimientos", "reporte.xlsx", JsonSerializer.SerializeToElement(new { }));

        var resultado = await controlador.ExportarReporteRequerimientos(request, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorExport.Verify(e => e.EjecutarAsync<ReporteRequerimientosExportarRequest, ReporteRequerimientosItemDto>(
            It.IsAny<ExportarReporteRequest>(),
            TipoReporte.Requerimientos,
            "Reporte de Requerimientos",
            "Requerimientos",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ConsultarReporteLiquidacionResumen

    [Fact]
    public async Task ConsultarReporteLiquidacionResumen_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteLiquidacionResumenConsultaRequest>(),
                It.IsAny<Func<ReporteLiquidacionResumenConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteLiquidacionResumenItemDto>>>>(),
                "Reporte de Liquidación Resumen",
                "LiquidacionResumen",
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

        var request = new ReporteLiquidacionResumenConsultaRequest("2025-11");

        var resultado = await controlador.ConsultarReporteLiquidacionResumen(request, 1, 100, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.IsAny<ReporteLiquidacionResumenConsultaRequest>(),
            It.IsAny<Func<ReporteLiquidacionResumenConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteLiquidacionResumenItemDto>>>>(),
            "Reporte de Liquidación Resumen",
            "LiquidacionResumen",
            1,
            100,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ConsultarReporteLiquidacionMensualProducto

    [Fact]
    public async Task ConsultarReporteLiquidacionMensualProducto_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteLiquidacionMensualProductoConsultaRequest>(),
                It.IsAny<Func<ReporteLiquidacionMensualProductoConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteLiquidacionMensualProductoItemDto>>>>(),
                "Reporte de Liquidación Mensual por Producto",
                "LiquidacionMensualProducto",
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

        var request = new ReporteLiquidacionMensualProductoConsultaRequest("2025-11");

        var resultado = await controlador.ConsultarReporteLiquidacionMensualProducto(request, 1, 100, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.IsAny<ReporteLiquidacionMensualProductoConsultaRequest>(),
            It.IsAny<Func<ReporteLiquidacionMensualProductoConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteLiquidacionMensualProductoItemDto>>>>(),
            "Reporte de Liquidación Mensual por Producto",
            "LiquidacionMensualProducto",
            1,
            100,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ConsultarReporteLiquidacionDistribucionPrimas

    [Fact]
    public async Task ConsultarReporteLiquidacionDistribucionPrimas_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteLiquidacionDistribucionPrimasConsultaRequest>(),
                It.IsAny<Func<ReporteLiquidacionDistribucionPrimasConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteLiquidacionDistribucionPrimasItemDto>>>>(),
                "Reporte de Liquidación Distribución de Primas",
                "LiquidacionDistribucionPrimas",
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

        var request = new ReporteLiquidacionDistribucionPrimasConsultaRequest("2025-11");

        var resultado = await controlador.ConsultarReporteLiquidacionDistribucionPrimas(request, 1, 100, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.IsAny<ReporteLiquidacionDistribucionPrimasConsultaRequest>(),
            It.IsAny<Func<ReporteLiquidacionDistribucionPrimasConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteLiquidacionDistribucionPrimasItemDto>>>>(),
            "Reporte de Liquidación Distribución de Primas",
            "LiquidacionDistribucionPrimas",
            1,
            100,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region ExportarReporteLiquidacion

    [Fact]
    public async Task ExportarReporteLiquidacion_ConRequestValido_DeberiaRetornarOkConFileNameYContent()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        mockRegistrador
            .Setup(r => r.GenerarNombreArchivoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("RptReporteLiquidacion_2025-11.xlsx");
        mockRegistrador
            .Setup(r => r.RegistrarAsync(It.IsAny<RegistrarAuditoriaExportacionRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var mockExportarLiquidacionCompleto = new Mock<IExportarReporteLiquidacionCompletoServicio>();
        mockExportarLiquidacionCompleto
            .Setup(s => s.ExportarAsync(It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new byte[] { 1, 2, 3 }, 10));

        var exportService = CrearExportServiceMinimo();

        var controlador = CrearControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService,
            mockExportarLiquidacionCompleto.Object);

        var filtros = JsonSerializer.SerializeToElement(new { fechaAnioMes = "2025-11" });
        var request = new ExportarReporteRequest(ExportType.Excel, "REPORTE DE LIQUIDACIÓN", "", filtros);

        var resultado = await controlador.ExportarReporteLiquidacion(request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);
        mockExportarLiquidacionCompleto.Verify(s => s.ExportarAsync(It.IsAny<ExportarReporteRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        mockRegistrador.Verify(r => r.GenerarNombreArchivoAsync("ReporteLiquidacion", null, null, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportarReporteLiquidacion_ConTipoExportacionNoExcel_DeberiaRetornarBadRequest()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        var exportService = CrearExportServiceMinimo();

        var controlador = CrearControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService);

        var filtros = JsonSerializer.SerializeToElement(new { fechaAnioMes = "2025-11" });
        var request = new ExportarReporteRequest((ExportType)99, "REPORTE DE LIQUIDACIÓN", "", filtros);

        var resultado = await controlador.ExportarReporteLiquidacion(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    #endregion
}
