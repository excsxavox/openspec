using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Api.Servicios.Incentivos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// API de incentivos «mis ventas»: mismos filtros geográficos y de periodo que <see cref="IncentivosPorVentasControlador"/>.
/// Las ventas en precarga no se filtran por <c>Ventas.IdVendedor</c> salvo que el cliente envíe un GUID de vendedor en <c>filtrosDinamicos</c>
/// (p. ej. <c>idUsuarioVendedor</c>). Reutiliza <see cref="IConsultarIncentivosPorAgenciaCasoDeUso"/> con precarga CUB para el desglose por agrupación.
/// La fila «Meta agencia en PUNTOS» usa la misma tubería que <see cref="IncentivosPorPuntosControlador"/> (<c>UsarEjecutivosDesdePresupuestoIncentivos</c> + meta internacional <c>MetaPuntosGerenteNivel1</c>), manteniendo la meta a nivel agencia aunque las ventas vengan filtradas por vendedor.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/incentivo-mis-ventas")]
[Produces("application/json")]
[Tags("Incentivos")]
public class IncentivosMisVentasControlador : VentasControladorBase
{
    private readonly IConsultarIncentivoMisVentasRespuestaOrquestadorServicio _orquestadorRespuestaMisVentas;
    private readonly IConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso _consultarDetalleCobrosAgrupacionCasoDeUso;

    /// <summary>
    /// Inicializa el controlador con el orquestador de respuesta y el caso de uso opcional de detalle por celda.
    /// </summary>
    public IncentivosMisVentasControlador(
        ILoggerPort loggerEventGrid,
        IConsultarIncentivoMisVentasRespuestaOrquestadorServicio orquestadorRespuestaMisVentas,
        IConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso consultarDetalleCobrosAgrupacionCasoDeUso)
        : base(loggerEventGrid)
    {
        _orquestadorRespuestaMisVentas = orquestadorRespuestaMisVentas
            ?? throw new ArgumentNullException(nameof(orquestadorRespuestaMisVentas));
        _consultarDetalleCobrosAgrupacionCasoDeUso = consultarDetalleCobrosAgrupacionCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarDetalleCobrosAgrupacionCasoDeUso));
    }

    /// <summary>
    /// Consulta incentivos «mis ventas». Cuerpo: <see cref="ConsultarIncentivosPorVentasRequest"/>
    /// (<c>idTenant</c>, <c>periodo</c>, filtros geográficos, fechas, etc.). Opcionalmente <c>filtrosDinamicos</c> con GUID de vendedor para acotar <c>Ventas.IdVendedor</c>.
    /// Opcional: <c>detalleCobrosAgrupacion</c> con <c>codigoLinea</c>, <c>claveMes</c> (<c>yyyy-MM</c>), <c>paginaDetalle</c> y <c>tamanoPaginaDetalle</c>
    /// devuelve en la misma respuesta las filas del modal en esa celda (<c>filasDetalleCobrosAgrupacion</c> + <c>paginado</c> en la celda).
    /// </summary>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosMisVentasConsultarRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Consultar(
        [FromBody] ConsultarIncentivosPorVentasRequest? request,
        CancellationToken cancellationToken = default)
    {
        var solicitudAgencia = IncentivosMisVentasSolicitudPreparacionHelper.PrepararSolicitudAgencia(request, LoggerEventGrid);
        var errorValidacion = ValidarConsultarMisVentas(solicitudAgencia, request);
        if (errorValidacion != null)
        {
            return errorValidacion;
        }

        var opcionDetalle = request?.DetalleCobrosAgrupacion;

        try
        {
            var resultadoOrquestacion = await _orquestadorRespuestaMisVentas
                .EjecutarAsync(solicitudAgencia, cancellationToken)
                .ConfigureAwait(false);

            var errorDetalle = await AdjuntarDetalleCobrosAgrupacionSiSolicitadoAsync(
                opcionDetalle,
                resultadoOrquestacion.SalidaIncentivosPorAgencia,
                solicitudAgencia,
                resultadoOrquestacion.Respuesta,
                cancellationToken).ConfigureAwait(false);
            if (errorDetalle != null)
            {
                return errorDetalle;
            }

            return this.Respuesta(
                RespuestaApi<IncentivosMisVentasConsultarRespuestaDto>.Exito(
                    resultadoOrquestacion.Respuesta,
                    "Incentivos mis ventas consultados exitosamente"));
        }
        catch (Exception ex)
        {
            return ex switch
            {
                UnauthorizedAccessException uex => ManejarErrorAutorizacion(uex, "consultar incentivos mis ventas"),
                ArgumentException ae => BadRequest(ae.Message),
                InvalidOperationException ioe => BadRequest(ioe.Message),
                _ => ManejarErrorGeneral(ex, "consultar incentivos mis ventas")
            };
        }
    }

    private BadRequestObjectResult? ValidarConsultarMisVentas(
        ConsultarIncentivosPorAgenciaRequest solicitudAgencia,
        ConsultarIncentivosPorVentasRequest? request)
    {
        if (solicitudAgencia.Pagina.HasValue != solicitudAgencia.TamanoPagina.HasValue)
        {
            return BadRequest("Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.");
        }

        if (!EsDetalleCobrosAgrupacionOpcionalCoherente(request?.DetalleCobrosAgrupacion))
        {
            return BadRequest(
                "Para el detalle de cobros por agrupación deben enviarse juntos 'codigoLinea' y 'claveMes', u omitir el objeto 'detalleCobrosAgrupacion'.");
        }

        return null;
    }

    private static bool EsDetalleCobrosAgrupacionOpcionalCoherente(
        IncentivosMisVentasDetalleCobrosAgrupacionEnConsultaDto? detalle)
    {
        if (detalle == null)
        {
            return true;
        }

        var tieneLinea = !string.IsNullOrWhiteSpace(detalle.CodigoLinea);
        var tieneMes = !string.IsNullOrWhiteSpace(detalle.ClaveMes);
        return tieneLinea == tieneMes;
    }

    private async Task<IActionResult?> AdjuntarDetalleCobrosAgrupacionSiSolicitadoAsync(
        IncentivosMisVentasDetalleCobrosAgrupacionEnConsultaDto? opcionDetalle,
        ConsultarIncentivosPorAgenciaConsultaSalidaDto salida,
        ConsultarIncentivosPorAgenciaRequest solicitudAgencia,
        IncentivosMisVentasConsultarRespuestaDto respuesta,
        CancellationToken cancellationToken)
    {
        if (opcionDetalle == null
            || string.IsNullOrWhiteSpace(opcionDetalle.CodigoLinea)
            || string.IsNullOrWhiteSpace(opcionDetalle.ClaveMes))
        {
            return null;
        }

        var paginaDetalle = opcionDetalle.PaginaDetalle >= 1 ? opcionDetalle.PaginaDetalle : 1;
        var tamanoDetalle = opcionDetalle.TamanoPaginaDetalle >= 1 ? opcionDetalle.TamanoPaginaDetalle : 10;
        var codigoLinea = opcionDetalle.CodigoLinea.Trim();
        var claveMes = opcionDetalle.ClaveMes.Trim();
        var datosDetalle = await _consultarDetalleCobrosAgrupacionCasoDeUso
            .EjecutarConSalidaIncentivosPorAgenciaAsync(
                salida,
                solicitudAgencia,
                codigoLinea,
                claveMes,
                paginaDetalle,
                tamanoDetalle,
                cancellationToken)
            .ConfigureAwait(false);

        if (!IncentivosMisVentasConsultaAdjuntarDetalleCobrosAgrupacionHelper.IntentarAdjuntar(
                respuesta,
                codigoLinea,
                claveMes,
                datosDetalle))
        {
            return BadRequest(
                "No se encontró la celda indicada: revise 'codigoLinea' y 'claveMes' respecto a la tabla principal.");
        }

        IncentivosMisVentasConsultarRespuestaMapeoHelper.SincronizarConceptosCalculoConSecciones(respuesta);
        return null;
    }

}
