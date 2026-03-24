using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Servicios;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Api.PruebasUnitarias;

/// <summary>
/// Fábrica de <see cref="ReporteCasosDeUsoAgrupados"/> con mocks para pruebas de controladores API (ventas, facturación, etc.).
/// </summary>
public static class ReporteCasosDeUsoAgrupadosFabricaParaPruebasApi
{
    /// <summary>
    /// Crea la agrupación completa con repositorios simulados.
    /// </summary>
    /// <param name="detallePagosRepositorio">Opcional: repositorio de detalle de pagos para casos de uso de ventas.</param>
    public static ReporteCasosDeUsoAgrupados Crear(IDetallePagosRepositorio? detallePagosRepositorio = null)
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
        var mockSiniestrosRepo = new Mock<ISiniestrosRepositorio>();
        var mockDigitalizacionRepo = new Mock<IDigitalizacionRepositorio>();
        mockDigitalizacionRepo.Setup(r => r.ConsultarDigitalizacionAsync(
                It.IsAny<ReporteDigitalizacionConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteDigitalizacionItemDto>(), 0));
        mockDigitalizacionRepo.Setup(r => r.ConsultarDigitalizacionParaExportarAsync(
                It.IsAny<ReporteDigitalizacionExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteDigitalizacionItemDto>());

        var mockRequerimientosRepo = new Mock<IRequerimientosRepositorio>();
        var mockLiquidacionResumenRepo = new Mock<ILiquidacionResumenRepositorio>();
        var mockLiquidacionMensualProductoRepo = new Mock<ILiquidacionMensualProductoRepositorio>();
        var mockLiquidacionDistribucionPrimasRepo = new Mock<ILiquidacionDistribucionPrimasRepositorio>();

        var repoDetallePagos = detallePagosRepositorio ?? new Mock<IDetallePagosRepositorio>().Object;
        var ventas = new ReporteCasosDeUsoVentas(
            new ConsultarVentasCasoDeUso(mockVentaRepo.Object),
            new ConsultarTotalesCasoDeUso(mockTotalRepo.Object, mockLoggerPort.Object),
            new ConsultarCancelacionesCasoDeUso(mockCancelacionRepo.Object, mockLoggerPort.Object),
            new ConsultarDetallePagosCasoDeUso(repoDetallePagos, mockLoggerPort.Object),
            new ConsultarTotalesDetallePagosCasoDeUso(repoDetallePagos, mockLoggerPort.Object),
            new ConsultarDetallePagosGrupalesCasoDeUso(repoDetallePagos, mockLoggerPort.Object));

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

        var liquidacionResumen = new ReporteCasosDeUsoLiquidacionResumen(
            new ConsultarLiquidacionResumenCasoDeUso(mockLiquidacionResumenRepo.Object, mockLoggerPort.Object));
        var liquidacionMensualProducto = new ReporteCasosDeUsoLiquidacionMensualProducto(
            new ConsultarLiquidacionMensualProductoCasoDeUso(mockLiquidacionMensualProductoRepo.Object, mockLoggerPort.Object));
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
            movimientoAgencias, siniestros, digitalizacion, requerimientos,
            liquidacionResumen, liquidacionMensualProducto, liquidacionDistribucionPrimas,
            liquidacionTotalesCabecera);

        return new ReporteCasosDeUsoAgrupados(operativos, administrativos, facturacion);
    }
}
