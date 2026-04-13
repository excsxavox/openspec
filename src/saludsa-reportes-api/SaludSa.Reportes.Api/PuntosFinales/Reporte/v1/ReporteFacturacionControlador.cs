using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using Reportes.Api.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Reporte.v1;

/// <summary>
/// Controlador para reportes de facturación (base facturación).
/// Expone reportes de facturación: POST con filtros en body (<see cref="LiquidacionTotalesCabeceraConsultaRequest"/>) y paginación opcional en query.
/// </summary>
[Authorize]
[ApiController]
[ValidarPaginacion]
[Route("api/reportes/v1/facturacion")]
[Produces("application/json")]
public class ReporteFacturacionControlador : ReporteBaseControlador
{
    private const string ReporteLiquidacionTotalesCabecera = "LiquidacionTotalesCabecera";
    private const string ReportePagosMensualesPrimerPagoDesglose = "PagosMensualesPrimerPagoDesglose";
    private const string ReportePagosMensualesSegundoPagoDesglose = "PagosMensualesSegundoPagoDesglose";
    private const string ReporteCobrosNoRealizadosDesgloce = "CobrosNoRealizadosDesgloce";
    private const string ReporteLiquidacionCabeceraSubDetalleDiario = "LiquidacionCabeceraSubDetalleDiario";
    private const string ReporteTarifaPlanProductoComponentesPrimas = "TarifaPlanProductoComponentesPrimas";
    private const string ReporteLiquidacionTotalesPrima = "LiquidacionTotalesPrima";

    /// <summary>
    /// Inicializa el controlador con dependencias compartidas.
    /// </summary>
    public ReporteFacturacionControlador(
        ILoggerPort loggerEventGrid,
        ReporteCasosDeUsoAgrupados casosDeUso,
        IEjecutorExportacionReporteServicio ejecutorExportacion,
        IEjecutorConsultaReporteServicio ejecutorConsulta,
        IRegistradorAuditoriaExportacion registradorAuditoria,
        ExportService exportService)
        : base(loggerEventGrid, casosDeUso, ejecutorExportacion, ejecutorConsulta, registradorAuditoria, exportService)
    {
    }

    /// <summary>
    /// Consulta el Reporte de Liquidación Totales Cabecera (sl_rp_liquidacion_totales_cabecera) con filtros por fechas, Productos, Planes, Sponsors y GrupoProducto. Soporta paginación opcional.
    /// </summary>
    [HttpPost("liquidacion-totales-cabecera/consultar")]
    [Tags("Facturación - Liquidación Totales Cabecera")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<LiquidacionTotalesCabeceraItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<LiquidacionTotalesCabeceraItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarLiquidacionTotalesCabecera(
        [FromBody] LiquidacionTotalesCabeceraConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Facturacion.LiquidacionTotalesCabecera.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Liquidación Totales Cabecera",
            ReporteLiquidacionTotalesCabecera,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Consulta el Reporte de Pagos Mensuales Primer Pago Desglose (sl_rp_liquidacion_pagos_mensuales_primer_pago_desglose) con filtros por fechas, Productos, Planes, Sponsors y GrupoProducto. Soporta paginación opcional.
    /// </summary>
    [HttpPost("pagos-mensuales-primer-pago-desglose/consultar")]
    [Tags("Facturación - Pagos Mensuales Primer Pago Desglose")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarPagosMensualesPrimerPagoDesglose(
        [FromBody] LiquidacionTotalesCabeceraConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Facturacion.PagosMensualesPrimerPagoDesglose.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Pagos Mensuales Primer Pago Desglose",
            ReportePagosMensualesPrimerPagoDesglose,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Consulta el Reporte de Pagos Mensuales Segundo Pago Desglose (sl_rp_liquidacion_pagos_mensuales_segundo_pago_desglose, PRIMER_PAGO = 0) con filtros por fechas, Productos, Planes, Sponsors y GrupoProducto. Soporta paginación opcional.
    /// </summary>
    [HttpPost("pagos-mensuales-segundo-pago-desglose/consultar")]
    [Tags("Facturación - Pagos Mensuales Segundo Pago Desglose")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarPagosMensualesSegundoPagoDesglose(
        [FromBody] LiquidacionTotalesCabeceraConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Facturacion.PagosMensualesSegundoPagoDesglose.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Pagos Mensuales Segundo Pago Desglose",
            ReportePagosMensualesSegundoPagoDesglose,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Consulta el Reporte de Cobros No Realizados Desglose (<c>sl_rp_liquidacion_cobros_no_realizados_desgloce</c>).
    /// Mismo body que liquidación totales cabecera: <c>fechaHasta</c> (dd/MM/yyyy, define el mes), opcionalmente <c>productos</c>, <c>planes</c>, <c>sponsors</c>, <c>grupoProducto</c>. <c>FechaDesde</c> del body no aplica a la lógica del reporte.
    /// Periodo = intervalo medioabierto <c>[día 1 del mes 00:00, 00:00 del día después de min(último día del mes, hoy))</c>;
    /// <c>CMP_FECHA_A_PAGAR</c> en ese rango; <c>CMP_FECHA_PAGADA</c> nula o fuera del mismo rango. Paginación opcional: <c>pagina</c>, <c>tamanoPagina</c>.
    /// </summary>
    [HttpPost("cobros-no-realizados-desglose/consultar")]
    [Tags("Facturación - Cobros No Realizados Desglose")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<LiquidacionCobrosNoRealizadosDesgloceItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<LiquidacionCobrosNoRealizadosDesgloceItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarCobrosNoRealizadosDesgloce(
        [FromBody] LiquidacionTotalesCabeceraConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Facturacion.CobrosNoRealizadosDesgloce.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Cobros No Realizados Desglose",
            ReporteCobrosNoRealizadosDesgloce,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Consulta el Reporte de Liquidación Cabecera Sub Detalle Diario (sl_rp_liquidacion_cabecera_sub_detalle_diario).
    /// Filtro por rango de FECHA_VIGENCIA: <c>FechaHasta</c> incluye el día (hasta 23:59:59 del calendario); <c>FechaDesde</c> desde inicio de día.
    /// Con ambas fechas (dd/MM/yyyy), rango en vigencia; si solo <c>FechaHasta</c>, desde el día 1 del mes hasta fin de día de <c>FechaHasta</c>. Mismos filtros opcionales Productos, Planes, Sponsors, GrupoProducto.
    /// </summary>
    [HttpPost("liquidacion-cabecera-sub-detalle-diario/consultar")]
    [Tags("Facturación - Cabecera Sub Detalle Diario")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<LiquidacionCabeceraSubDetalleDiarioItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<LiquidacionCabeceraSubDetalleDiarioItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarLiquidacionCabeceraSubDetalleDiario(
        [FromBody] LiquidacionTotalesCabeceraConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Facturacion.CabeceraSubDetalleDiario.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Liquidación Cabecera Sub Detalle Diario",
            ReporteLiquidacionCabeceraSubDetalleDiario,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Consulta el reporte de componentes de tarifa y primas (join <c>sl_rp_tarifas_plan_producto</c>, ASB y <c>sl_svo_pago_cuota</c>).
    /// Mismo body que el resto de facturación (<see cref="LiquidacionTotalesCabeceraConsultaRequest"/>).
    /// Filtro de fechas sobre <c>CMP_FECHA_PAGADA</c>: si solo <paramref name="request"/>.FechaHasta, mes calendario completo; con FechaDesde y FechaHasta, rango inclusivo en fecha pagada (&gt;= desde y &lt; día siguiente de hasta).
    /// Filtros opcionales por listas: planes, sponsors, productos (<c>ID_PRODUCTO</c>), grupo producto (<c>ID_GRUPO_PRODUCTO</c>).
    /// </summary>
    [HttpPost("tarifa-plan-producto-componentes-primas/consultar")]
    [Tags("Facturación - Tarifa plan producto (componentes y primas)")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<TarifaPlanProductoComponentesPrimasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<TarifaPlanProductoComponentesPrimasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarTarifaPlanProductoComponentesPrimas(
        [FromBody] LiquidacionTotalesCabeceraConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Facturacion.TarifaPlanProductoComponentesPrimas.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Tarifa Plan Producto Componentes y Primas",
            ReporteTarifaPlanProductoComponentesPrimas,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Consulta el reporte de liquidación totales prima (<c>sl_rp_liquidacion_totales_prima</c>): agrupación por dimensiones + prima + total tarifa,
    /// con <c>SUM(PRIMA)</c> y suma condicional de <c>CMP_MONTO</c> cuando <c>ID_ESTADO_DE_PAGO</c> = 6.
    /// Filtro de fechas sobre <c>CMP_FECHA_PAGADA</c>: <c>FechaHasta</c> incluye el día; mes completo si solo <c>FechaHasta</c>; rango con <c>FechaDesde</c> y <c>FechaHasta</c>.
    /// Mismos filtros opcionales por listas que el resto de facturación.
    /// </summary>
    [HttpPost("liquidacion-totales-prima/consultar")]
    [Tags("Facturación - Liquidación Totales Prima")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<LiquidacionTotalesPrimaItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<LiquidacionTotalesPrimaItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarLiquidacionTotalesPrima(
        [FromBody] LiquidacionTotalesCabeceraConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Facturacion.LiquidacionTotalesPrima.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Liquidación Totales Prima",
            ReporteLiquidacionTotalesPrima,
            pagina,
            tamanoPagina,
            cancellationToken);
    }
}
