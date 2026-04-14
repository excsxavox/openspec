using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Controlador para consultar incentivos por agencia. Expone la ruta base y delega en el caso de uso.
/// La exportación Excel del flujo ejecutivo está en <c>SaludSa.Reportes.Api</c> (<c>api/reportes/v1/incentivos-por-agencia/exportar/flujo-ejecutivo/excel</c>).
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/incentivos-por-agencia")]
[Produces("application/json")]
[Tags("Incentivos")]
public class IncentivosPorAgenciaControlador : VentasControladorBase
{
    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;

    /// <summary>
    /// Inicializa el controlador con el caso de uso de incentivos por agencia.
    /// </summary>
    /// <param name="loggerEventGrid">Logger de eventos.</param>
    /// <param name="consultarIncentivosPorAgenciaCasoDeUso">Caso de uso de consulta.</param>
    public IncentivosPorAgenciaControlador(
        ILoggerPort loggerEventGrid,
        IConsultarIncentivosPorAgenciaCasoDeUso consultarIncentivosPorAgenciaCasoDeUso)
        : base(loggerEventGrid)
    {
        _consultarIncentivosPorAgenciaCasoDeUso = consultarIncentivosPorAgenciaCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPorAgenciaCasoDeUso));
    }

    /// <summary>
    /// Consulta incentivos por agencia. Cuerpo: sponsor (<c>idTenant</c>, <c>idCompania</c>, etc.), fechas, <c>periodo</c> o <c>tipoPeriodo</c>,
    /// y al menos un filtro geográfico: <c>idLugar</c> (GUID(s) en <c>ZonificacionVenta.IdLugar</c>) y/o región, zona y/o agencia; el modo de <c>ventas</c> (<c>Ejecutivo</c> resumen / <c>Agencia</c> detalle) depende solo de <c>agencia</c> y <c>seleccionadoTodos</c> (ver <c>IncentivosPorAgenciaDetalleVentasHelper</c>); filtros dinámicos pueden traer <c>idLugar</c>/<c>id_lugar</c>/<c>lugar</c>.
    /// El flujo se enruta por <c>idAffinity</c> (o <c>idTenant</c> numérico): <c>9</c> = internacional (CUB + digitalización en tabla); otro valor positivo = Hunter (conteo mensual ventas con <c>ZonificacionVenta</c> por vendedor, sin CUB ni digitalización).
    /// Si se envía uno de pagina/tamanoPagina en el cuerpo, deben enviarse ambos.
    /// </summary>
    /// <param name="request">Filtros obligatorios de búsqueda y opcionales de compañía y paginación.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><c>data</c> con <see cref="ConsultarIncentivosPorAgenciaConsultaSalidaDto.Filas"/>, <see cref="ConsultarIncentivosPorAgenciaConsultaSalidaDto.VentasPrimeraCuotaCubPorPeriodo"/> y, si aplica, <see cref="ConsultarIncentivosPorAgenciaConsultaSalidaDto.Paginado"/>.</returns>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarIncentivosPorAgenciaConsultaSalidaDto>), StatusCodes.Status200OK)]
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
            var salida = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(request, cancellationToken)
                .ConfigureAwait(false);

            return this.Respuesta(
                RespuestaApi<ConsultarIncentivosPorAgenciaConsultaSalidaDto>.Exito(
                    salida,
                    "Incentivos por agencia consultados exitosamente"));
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
}
