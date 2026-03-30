using System.Globalization;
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

    /// <summary>
    /// Crea casos de uso con mocks. Si se pasa <paramref name="detallePagosRepositorio"/>, se usa para Ventas (totales y detalle).
    /// </summary>
    private static ReporteCasosDeUsoAgrupados CrearCasosDeUsoConMocks(IDetallePagosRepositorio? detallePagosRepositorio = null)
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
        mockLiquidacionResumenRepo
            .Setup(r => r.ConsultarLiquidacionResumenAsync(It.IsAny<ReporteLiquidacionResumenConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteLiquidacionResumenItemDto>(), 0));
        mockLiquidacionResumenRepo
            .Setup(r => r.ConsultarLiquidacionResumenParaExportarAsync(It.IsAny<ReporteLiquidacionResumenExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteLiquidacionResumenItemDto>());
        var mockLiquidacionMensualProductoRepo = new Mock<ILiquidacionMensualProductoRepositorio>();
        mockLiquidacionMensualProductoRepo
            .Setup(r => r.ConsultarLiquidacionMensualProductoAsync(It.IsAny<ReporteLiquidacionMensualProductoConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteLiquidacionMensualProductoItemDto>(), 0));
        mockLiquidacionMensualProductoRepo
            .Setup(r => r.ConsultarLiquidacionMensualProductoParaExportarAsync(It.IsAny<ReporteLiquidacionMensualProductoExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteLiquidacionMensualProductoItemDto>());
        var mockLiquidacionDistribucionPrimasRepo = new Mock<ILiquidacionDistribucionPrimasRepositorio>();
        mockLiquidacionDistribucionPrimasRepo
            .Setup(r => r.ConsultarLiquidacionDistribucionPrimasAsync(It.IsAny<ReporteLiquidacionDistribucionPrimasConsultaRequest>(), 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteLiquidacionDistribucionPrimasItemDto>(), 0));
        mockLiquidacionDistribucionPrimasRepo
            .Setup(r => r.ConsultarLiquidacionDistribucionPrimasParaExportarAsync(It.IsAny<ReporteLiquidacionDistribucionPrimasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReporteLiquidacionDistribucionPrimasItemDto>());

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

    #region ConsultarReporteDigitalizacion

    [Fact]
    public async Task ConsultarReporteDigitalizacion_ConRequestNull_DeberiaRetornarBadRequest()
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

        var resultado = await controlador.ConsultarReporteDigitalizacion(null!, null, null, CancellationToken.None);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal("El request es requerido", badRequestResult.Value);
    }

    [Fact]
    public async Task ConsultarReporteDigitalizacion_ConFechaHastaFaltante_DeberiaRetornarBadRequest()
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

        var request = new ReporteDigitalizacionConsultaRequest(FechaHasta: "");

        var resultado = await controlador.ConsultarReporteDigitalizacion(request, null, null, CancellationToken.None);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = badRequestResult.Value as SaludSa.Compartido.Aplicacion.Contratos.RespuestaApi;
        Assert.NotNull(respuesta);
        Assert.Contains("fechaHasta", respuesta.Resultado.Mensaje);
        mockLogger.Verify(l => l.Warning(
            It.Is<string>(s => s != null && s.Contains("Validaci") && s.Contains("fallida") && s.Contains("consulta") && s.Contains("digitaliz")),
            It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarReporteDigitalizacion_ConIdentificacionTitular_SinFechaHasta_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteDigitalizacionConsultaRequest>(),
                It.IsAny<Func<ReporteDigitalizacionConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto>>>>(),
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

        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: null,
            IdentificacionTitular: "1003492152",
            Estado: "ACTIVO",
            Documentos: "DIGITALIZADOS");

        var resultado = await controlador.ConsultarReporteDigitalizacion(request, 1, 10, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.Is<ReporteDigitalizacionConsultaRequest>(r => r.IdentificacionTitular == "1003492152" && r.FechaHasta == null),
            It.IsAny<Func<ReporteDigitalizacionConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto>>>>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            1,
            10,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarReporteDigitalizacion_ConRequestValido_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteDigitalizacionConsultaRequest>(),
                It.IsAny<Func<ReporteDigitalizacionConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto>>>>(),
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

        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: "31/12/2025",
            FechaDesde: "01/01/2025",
            Productos: ["PLAN_BASICO"],
            Planes: ["PLATA"],
            Sponsors: ["03036ac4-a215-47e5-882b-7f3c334cdad2"],
            Estado: "b620b27a-6fd4-4370-8c75-4871d04623fd");

        var resultado = await controlador.ConsultarReporteDigitalizacion(request, 1, 10, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.IsAny<ReporteDigitalizacionConsultaRequest>(),
            It.IsAny<Func<ReporteDigitalizacionConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto>>>>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            1,
            10,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarReporteDigitalizacion_ConExcepcionGenerica_DeberiaRetornarInternalServerError()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteDigitalizacionConsultaRequest>(),
                It.IsAny<Func<ReporteDigitalizacionConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto>>>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error simulado"));

        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        var exportService = CrearExportServiceMinimo();

        var controlador = CrearControlador(
            mockLogger.Object,
            casosDeUso,
            mockEjecutorExport.Object,
            mockEjecutorConsulta.Object,
            mockRegistrador.Object,
            exportService);

        var request = new ReporteDigitalizacionConsultaRequest(FechaHasta: "31/12/2025");

        var resultado = await controlador.ConsultarReporteDigitalizacion(request, null, null, CancellationToken.None);

        var statusCodeResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, statusCodeResult.StatusCode);
        mockLogger.Verify(l => l.Error(
            "Error al consultar reporte de digitalización",
            It.IsAny<Exception>(),
            It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarReporteDigitalizacion_ConFiltrosZonificacion_DeberiaPasarFiltrosAlEjecutor()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteDigitalizacionConsultaRequest>(),
                It.IsAny<Func<ReporteDigitalizacionConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto>>>>(),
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

        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            ["region"] = JsonSerializer.SerializeToElement(new List<string> { "144" }),
            ["zona"] = JsonSerializer.SerializeToElement(new List<string> { "193" }),
            ["agencia"] = JsonSerializer.SerializeToElement(new List<string> { "657" }),
            ["asesor"] = JsonSerializer.SerializeToElement(new List<string> { "guid-asesor-id" })
        };
        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: "31/12/2025",
            FechaDesde: "01/01/2025",
            Productos: null,
            Planes: null,
            Sponsors: null,
            Estado: null,
            IdentificacionTitular: null,
            Documentos: null,
            GruposProducto: null,
            SeleccionadoTodos: null)
        {
            FiltrosDinamicos = filtrosDinamicos
        };

        var resultado = await controlador.ConsultarReporteDigitalizacion(request, 1, 25, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.Is<ReporteDigitalizacionConsultaRequest>(req =>
                req.FiltrosDinamicos != null &&
                FiltrosDinamicosContiene(req.FiltrosDinamicos, "region", "144") &&
                FiltrosDinamicosContiene(req.FiltrosDinamicos, "zona", "193") &&
                FiltrosDinamicosContiene(req.FiltrosDinamicos, "agencia", "657") &&
                FiltrosDinamicosContiene(req.FiltrosDinamicos, "asesor", "guid-asesor-id")),
            It.IsAny<Func<ReporteDigitalizacionConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDigitalizacionItemDto>>>>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            1,
            25,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static bool FiltrosDinamicosContiene(Dictionary<string, JsonElement>? filtros, string clave, string valor)
    {
        if (filtros == null || !filtros.TryGetValue(clave, out var e))
            return false;
        try
        {
            var lista = JsonSerializer.Deserialize<List<string>>(e.GetRawText());
            return lista != null && lista.Contains(valor);
        }
        catch
        {
            return false;
        }
    }

    #endregion

    #region Reporte de Detalle de Pagos

    [Fact]
    public async Task ConsultarTotalesReporteDetallePagos_ConRequestValido_DeberiaRetornarOkConTotales()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var agregadosRepo = new ReporteDetallePagosTotalesAgregadosDto
        {
            TotalRegistros = 32,
            TotalCobrosPeriodoValor = 1488.50m
        };
        var mockDetallePagosRepo = new Mock<IDetallePagosRepositorio>();
        mockDetallePagosRepo
            .Setup(r => r.ObtenerTotalesDetallePagosAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agregadosRepo);

        var casosDeUso = CrearCasosDeUsoConMocks(mockDetallePagosRepo.Object);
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

        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026");

        var resultado = await controlador.ConsultarTotalesReporteDetallePagos(request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<ReporteDetallePagosTotalesDto>>(okResult.Value);
        Assert.NotNull(respuesta.Data);
        var cultura = CultureInfo.GetCultureInfo("es-EC");
        Assert.Equal(32.ToString("N0", cultura), respuesta.Data.TotalRegistros);
        Assert.Equal(1488.50m.ToString("N2", cultura), respuesta.Data.TotalCobrosPeriodoValor);
        Assert.Equal("2026-02-01", respuesta.Data.FechaDesde);
        Assert.Equal("2026-02-09", respuesta.Data.FechaHasta);
    }

    [Fact]
    public async Task ConsultarTotalesReporteDetallePagos_ConFechaHastaFaltante_DeberiaRetornarBadRequest()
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

        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "",
            FechaDesde: null);

        var resultado = await controlador.ConsultarTotalesReporteDetallePagos(request, CancellationToken.None);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequestResult.Value);
    }

    [Fact]
    public async Task ConsultarReporteDetallePagos_ConRequestValido_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<Func<ReporteDetallePagosConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDetallePagosItemDto>>>>(),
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

        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026");

        var resultado = await controlador.ConsultarReporteDetallePagos(request, 1, 25, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.IsAny<ReporteDetallePagosConsultaRequest>(),
            It.IsAny<Func<ReporteDetallePagosConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDetallePagosItemDto>>>>(),
            It.IsAny<string>(),
            "DetallePagos",
            1,
            25,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarReporteDetallePagosGrupales_ConRequestValido_DeberiaDelegarAEjecutorConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<Func<ReporteDetallePagosConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDetallePagosGrupalesItemDto>>>>(),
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

        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026");

        var resultado = await controlador.ConsultarReporteDetallePagosGrupales(request, 1, 25, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.IsAny<ReporteDetallePagosConsultaRequest>(),
            It.IsAny<Func<ReporteDetallePagosConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<ReporteDetallePagosGrupalesItemDto>>>>(),
            It.IsAny<string>(),
            "DetallePagosGrupales",
            1,
            25,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportarReporteDetallePagos_ConRequestValido_DeberiaDelegarAEjecutorExportacion()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new ExportarReporteRespuestaDto("RptDetallePagos.xlsx", "base64..."));
        mockEjecutorExport.Setup(e => e.EjecutarAsync<ReporteDetallePagosExportarRequest, ReporteDetallePagosItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.DetallePagos,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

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

        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Detalle de Pagos",
            "RptDetallePagos.xlsx",
            JsonSerializer.SerializeToElement(new { fechaHasta = "09/02/2026", fechaDesde = "01/02/2026" }));

        var resultado = await controlador.ExportarReporteDetallePagos(request, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorExport.Verify(
            e => e.EjecutarAsync<ReporteDetallePagosExportarRequest, ReporteDetallePagosItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.DetallePagos,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExportarReporteDetallePagosGrupales_ConRequestValido_DeberiaDelegarAEjecutorExportacion()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new ExportarReporteRespuestaDto("RptDetallePagosGrupales.xlsx", "base64..."));
        mockEjecutorExport.Setup(e => e.EjecutarAsync<ReporteDetallePagosExportarRequest, ReporteDetallePagosGrupalesItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.DetallePagosGrupales,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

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

        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Detalle de Pagos Grupales",
            "RptDetallePagosGrupales.xlsx",
            JsonSerializer.SerializeToElement(new { fechaHasta = "09/02/2026", fechaDesde = "01/02/2026" }));

        var resultado = await controlador.ExportarReporteDetallePagosGrupales(request, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorExport.Verify(
            e => e.EjecutarAsync<ReporteDetallePagosExportarRequest, ReporteDetallePagosGrupalesItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.DetallePagosGrupales,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region ExportarReporteDigitalizacion

    [Fact]
    public async Task ExportarReporteDigitalizacion_ConRequestNull_DeberiaRetornarBadRequest()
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

        var resultado = await controlador.ExportarReporteDigitalizacion(null!, CancellationToken.None);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal("El request es requerido", badRequestResult.Value);
    }

    [Fact]
    public async Task ExportarReporteDigitalizacion_ConFiltrosCompletos_DeberiaDelegarAEjecutorExportacion()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var respuestaEsperada = new FileContentResult([1, 2, 3], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        mockEjecutorExport.Setup(e => e.EjecutarAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.Digitalizacion,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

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

        var filtros = new ReporteDigitalizacionExportarRequest(
            FechaHasta: "12/02/2026",
            FechaDesde: "01/01/2026",
            Productos: ["PLAN_BASICO"],
            Planes: null,
            Sponsors: ["03036ac4-a215-47e5-882b-7f3c334cdad2"],
            Estado: "b620b27a-6fd4-4370-8c75-4871d04623fd",
            IdentificacionTitular: null,
            Documentos: null,
            GruposProducto: null,
            SeleccionadoTodos: null);

        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "digitalización",
            "reporte.xlsx",
            JsonSerializer.SerializeToElement(filtros));

        var resultado = await controlador.ExportarReporteDigitalizacion(request, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorExport.Verify(
            e => e.EjecutarAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.Digitalizacion,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExportarReporteDigitalizacion_ConEstructuraEstandar_DeberiaDelegarDirectamente()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var respuestaEsperada = new FileContentResult([1, 2, 3], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        mockEjecutorExport.Setup(e => e.EjecutarAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.Digitalizacion,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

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

        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "digitalización",
            "reporte.xlsx",
            JsonSerializer.SerializeToElement(new { fechaHasta = "12/02/2026" }));

        var resultado = await controlador.ExportarReporteDigitalizacion(request, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorExport.Verify(
            e => e.EjecutarAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.Digitalizacion,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExportarReporteDigitalizacion_ConExcepcionGenerica_DeberiaRetornarInternalServerError()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        mockEjecutorExport.Setup(e => e.EjecutarAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                It.IsAny<TipoReporte>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error simulado"));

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

        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "digitalización",
            "reporte.xlsx",
            JsonSerializer.SerializeToElement(new { fechaHasta = "12/02/2026" }));

        var resultado = await controlador.ExportarReporteDigitalizacion(request, CancellationToken.None);

        var statusCodeResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, statusCodeResult.StatusCode);
        mockLogger.Verify(l => l.Error(
            "Error al exportar reporte de digitalización",
            It.IsAny<Exception>(),
            It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    [Fact]
    public async Task ExportarReporteDigitalizacion_ConFiltrosZonificacion_DeberiaPasarFiltrosAlEjecutor()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = CrearCasosDeUsoConMocks();
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var respuestaEsperada = new FileContentResult([1, 2, 3], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        mockEjecutorExport.Setup(e => e.EjecutarAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(
                It.IsAny<ExportarReporteRequest>(),
                TipoReporte.Digitalizacion,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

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

        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            ["region"] = JsonSerializer.SerializeToElement(new List<string> { "144" }),
            ["zona"] = JsonSerializer.SerializeToElement(new List<string> { "193" }),
            ["agencia"] = JsonSerializer.SerializeToElement(new List<string> { "657" }),
            ["asesor"] = JsonSerializer.SerializeToElement(new List<string> { "guid-asesor-id" })
        };
        var filtros = new ReporteDigitalizacionExportarRequest(
            FechaHasta: "31/12/2025",
            FechaDesde: "01/01/2025",
            Productos: null,
            Planes: null,
            Sponsors: null,
            Estado: null,
            IdentificacionTitular: null,
            Documentos: null,
            GruposProducto: null,
            SeleccionadoTodos: null)
        {
            FiltrosDinamicos = filtrosDinamicos
        };

        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "digitalización",
            "reporte.xlsx",
            JsonSerializer.SerializeToElement(filtros));

        var resultado = await controlador.ExportarReporteDigitalizacion(request, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorExport.Verify(e => e.EjecutarAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(
            It.Is<ExportarReporteRequest>(req =>
                req.Filtros.ValueKind == JsonValueKind.Object &&
                req.Filtros.GetRawText().Contains("region") &&
                req.Filtros.GetRawText().Contains("zona") &&
                req.Filtros.GetRawText().Contains("agencia") &&
                req.Filtros.GetRawText().Contains("asesor")),
            TipoReporte.Digitalizacion,
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion
}
