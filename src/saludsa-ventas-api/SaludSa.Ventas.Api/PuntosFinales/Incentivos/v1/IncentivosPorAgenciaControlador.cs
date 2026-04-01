using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Controlador para consultar incentivos por agencia. Expone la ruta base y delega en el caso de uso.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/incentivos-por-agencia")]
[Produces("application/json")]
public class IncentivosPorAgenciaControlador : VentasControladorBase
{
    private const string MensajeExportacionRequiereFlujoEjecutivo =
        "La exportación Excel del flujo ejecutivo requiere la misma solicitud que la vista resumen por agencia/sucursal: use resumen por sucursal (sin modo detalle por vendedor).";

    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;
    private readonly IExportarIncentivosPorAgenciaFlujoEjecutivoExcelServicio _exportarFlujoEjecutivoExcelServicio;

    /// <summary>
    /// Inicializa el controlador con el caso de uso de incentivos por agencia.
    /// </summary>
    /// <param name="loggerEventGrid">Logger de eventos.</param>
    /// <param name="consultarIncentivosPorAgenciaCasoDeUso">Caso de uso de consulta.</param>
    /// <param name="exportarFlujoEjecutivoExcelServicio">Servicio de exportación Excel (flujo ejecutivo).</param>
    public IncentivosPorAgenciaControlador(
        ILoggerPort loggerEventGrid,
        IConsultarIncentivosPorAgenciaCasoDeUso consultarIncentivosPorAgenciaCasoDeUso,
        IExportarIncentivosPorAgenciaFlujoEjecutivoExcelServicio exportarFlujoEjecutivoExcelServicio)
        : base(loggerEventGrid)
    {
        _consultarIncentivosPorAgenciaCasoDeUso = consultarIncentivosPorAgenciaCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPorAgenciaCasoDeUso));
        _exportarFlujoEjecutivoExcelServicio = exportarFlujoEjecutivoExcelServicio
            ?? throw new ArgumentNullException(nameof(exportarFlujoEjecutivoExcelServicio));
    }

    /// <summary>
    /// Consulta incentivos por agencia. Cuerpo: sponsor (<c>idTenant</c>, <c>idCompania</c>, etc.), fechas, <c>periodo</c> o <c>tipoPeriodo</c>,
    /// y al menos un filtro geográfico: <c>idLugar</c> (GUID(s) en <c>ZonificacionVenta.IdLugar</c>) y/o región, zona y/o agencia; el modo de <c>ventas</c> (<c>Ejecutivo</c> resumen / <c>Agencia</c> detalle) depende solo de <c>agencia</c> y <c>seleccionadoTodos</c> (ver <c>IncentivosPorAgenciaDetalleVentasHelper</c>); filtros dinámicos pueden traer <c>idLugar</c>/<c>id_lugar</c>/<c>lugar</c>.
    /// Si se envía uno de pagina/tamanoPagina en el cuerpo, deben enviarse ambos.
    /// </summary>
    /// <param name="request">Filtros obligatorios de búsqueda y opcionales de compañía y paginación.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Listado o página vacía hasta implementar la lógica.</returns>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<FilaTablaIncentivosPorAgenciaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<FilaTablaIncentivosPorAgenciaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Consultar(
        [FromBody] ConsultarIncentivosPorAgenciaRequest? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarIncentivosPorAgenciaRequest();

        if (request.Pagina.HasValue != request.TamanoPagina.HasValue)
        {
            return BadRequest("Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.");
        }

        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }

        FiltrosIncentivosPorAgenciaHelper.AplicarFiltrosDinamicos(request);

        try
        {
            var resultado = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(request, cancellationToken)
                .ConfigureAwait(false);

            return this.RespuestaDesdeRepositorio(resultado, "Incentivos por agencia consultados exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar incentivos por agencia");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar incentivos por agencia");
            }

            return ManejarErrorGeneral(ex, "consultar incentivos por agencia");
        }
    }

    /// <summary>
    /// Exporta a Excel el resumen mensual y la tabla de ventas por agencia del flujo ejecutivo (mismos filtros que <c>POST consultar</c>, sin paginación).
    /// </summary>
    /// <param name="request">Misma carga útil que la consulta; se ignoran <c>pagina</c> y <c>tamanoPagina</c>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Archivo <c>.xlsx</c> con dos hojas.</returns>
    [HttpPost("exportar/flujo-ejecutivo/excel")]
    [Consumes("application/json")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarFlujoEjecutivoExcel(
        [FromBody] ConsultarIncentivosPorAgenciaRequest? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarIncentivosPorAgenciaRequest();

        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }

        FiltrosIncentivosPorAgenciaHelper.AplicarFiltrosDinamicos(request);

        if (!IncentivosPorAgenciaDetalleVentasHelper.DebeIncluirResumenVentasPorAgencia(request))
        {
            return BadRequest(MensajeExportacionRequiereFlujoEjecutivo);
        }

        request.Pagina = null;
        request.TamanoPagina = null;

        try
        {
            var resultado = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(request, cancellationToken)
                .ConfigureAwait(false);

            var filtros = IncentivosPorAgenciaFiltrosExportacionHelper.Construir(request);
            var sponsorIdCabecera = !string.IsNullOrWhiteSpace(request.IdTenant)
                ? request.IdTenant
                : request.CompaniaId;
            var cabeceraReportes = new ExportacionFlujoEjecutivoCabeceraReportesContextoDto(
                request.FechaInicio,
                request.FechaFin,
                sponsorIdCabecera);
            var excel = await _exportarFlujoEjecutivoExcelServicio
                .GenerarExcelFlujoEjecutivoAsync(resultado.Datos, filtros, cabeceraReportes, cancellationToken)
                .ConfigureAwait(false);

            var nombreArchivo =
                $"IncentivosPorAgencia_FlujoEjecutivo_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";

            return File(excel, ContentTypeExcel, nombreArchivo);
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "exportar incentivos por agencia (flujo ejecutivo) a Excel");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "exportar incentivos por agencia (flujo ejecutivo) a Excel");
            }

            return ManejarErrorGeneral(ex, "exportar incentivos por agencia (flujo ejecutivo) a Excel");
        }
    }
}
