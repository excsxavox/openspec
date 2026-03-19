using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.CasosDeUso;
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
/// Expone Liquidación Totales Cabecera, Pagos Mensuales Primer/Segundo Pago Desglose y Cobros No Realizados Desglose con los mismos parámetros de entrada.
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
    /// Consulta el Reporte de Cobros No Realizados Desglose (sl_rp_liquidacion_cobros_no_realizados_desgloce). Mes indicado por FechaHasta; periodo fin = min(último día del mes, fecha actual). Filtros: Productos, Planes, Sponsors, GrupoProducto. Orden: ANIO, ID. Soporta paginación opcional.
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
}
