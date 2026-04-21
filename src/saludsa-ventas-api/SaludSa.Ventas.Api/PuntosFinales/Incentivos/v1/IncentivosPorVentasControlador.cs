using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// API de consulta de incentivos por ventas: mismo caso de uso que agencia/puntos, pero con precarga sin CUB (solo <c>Ventas</c> con contrato Affinity y alcance por zonificación).
/// <see cref="IncentivosPorPuntosControlador"/> sí ejecuta precarga CUB; esta ruta no.
/// <see cref="Consultar"/> devuelve la tabla con <c>ciudad</c> y <c>departamento</c>; <see cref="ConsultarTotal"/> solo la fila <c>TOTALES</c>.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/incentivos-por-ventas")]
[Produces("application/json")]
[Tags("Incentivos")]
public class IncentivosPorVentasControlador : VentasControladorBase
{
    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;

    /// <summary>
    /// Inicializa el controlador con el caso de uso compartido de consulta de incentivos por agencia.
    /// </summary>
    /// <param name="loggerEventGrid">Logger de eventos.</param>
    /// <param name="consultarIncentivosPorAgenciaCasoDeUso">Caso de uso compartido con incentivos por agencia.</param>
    public IncentivosPorVentasControlador(
        ILoggerPort loggerEventGrid,
        IConsultarIncentivosPorAgenciaCasoDeUso consultarIncentivosPorAgenciaCasoDeUso)
        : base(loggerEventGrid)
    {
        _consultarIncentivosPorAgenciaCasoDeUso = consultarIncentivosPorAgenciaCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPorAgenciaCasoDeUso));
    }

    /// <summary>
    /// Consulta incentivos por ventas. Cuerpo: <see cref="ConsultarIncentivosPorVentasRequest"/> (sin <c>idAffinity</c> del sponsor;
    /// usar <c>idTenant</c> y/o <c>idCompania</c>/<c>companiaId</c>, fechas, periodo, filtros geográficos y opcionalmente <c>filtrosDinamicos</c>).
    /// No utiliza CUB: las ventas del período se calculan solo desde <c>Ventas</c> y el alcance geográfico vía zonificación.
    /// </summary>
    /// <param name="request">Filtros de la consulta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>
    /// <see cref="IncentivosPorVentasConsultarRespuestaDto"/>: <c>ciudad</c>, <c>departamento</c> y <c>filas</c> con <see cref="IncentivosPorVentasConsultaFilaDto"/> (periodo, vendedores, meta y ventas departamento, cumplimiento).
    /// </returns>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosPorVentasConsultarRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Consultar(
        [FromBody] ConsultarIncentivosPorVentasRequest? request,
        CancellationToken cancellationToken = default)
    {
        var solicitudAgencia = IncentivosPorVentasConsultaExportacionHelper.PrepararSolicitudParaConsulta(request);

        if (solicitudAgencia.Pagina.HasValue != solicitudAgencia.TamanoPagina.HasValue)
        {
            return BadRequest("Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.");
        }

        try
        {
            var salida = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudAgencia, cancellationToken)
                .ConfigureAwait(false);

            var respuesta = IncentivosPorVentasConsultaExportacionHelper.MapearConsultarPorVentasRespuesta(
                salida,
                solicitudAgencia);

            return this.Respuesta(
                RespuestaApi<IncentivosPorVentasConsultarRespuestaDto>.Exito(
                    respuesta,
                    "Incentivos por ventas consultados exitosamente"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar incentivos por ventas");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar incentivos por ventas");
            }

            return ManejarErrorGeneral(ex, "consultar incentivos por ventas");
        }
    }

    /// <summary>
    /// Devuelve solo los totales agregados de la tabla (fila <c>TOTALES</c>): mes, N° ejecutivos, meta período, N° ventas período y cumplimiento.
    /// Ignora <c>pagina</c> y <c>tamanoPagina</c> del cuerpo para calcular sobre el periodo completo.
    /// No ejecuta precarga ni filtros basados en CUB; las ventas del período provienen de <c>Ventas</c> con contrato Affinity y el alcance geográfico de zonificación.
    /// </summary>
    /// <param name="request">Mismo cuerpo que <see cref="Consultar"/> (<see cref="ConsultarIncentivosPorVentasRequest"/>).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><see cref="IncentivosPorVentasConsultarTotalRespuestaDto"/> dentro de <see cref="RespuestaApi{T}"/>.</returns>
    [HttpPost("consultar-total")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosPorVentasConsultarTotalRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarTotal(
        [FromBody] ConsultarIncentivosPorVentasRequest? request,
        CancellationToken cancellationToken = default)
    {
        var solicitudAgencia = IncentivosPorVentasConsultaExportacionHelper.PrepararSolicitudParaConsulta(request);
        var solicitudSinPaginacion = IncentivosPorVentasConsultaExportacionHelper.ClonarSolicitudSinPaginacion(solicitudAgencia);

        try
        {
            var salida = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudSinPaginacion, cancellationToken)
                .ConfigureAwait(false);

            var filaTotales = IncentivosPorVentasConsultaExportacionHelper.ObtenerFilaTotales(salida.Filas);
            var dto = filaTotales != null
                ? IncentivosPorVentasConsultarTotalRespuestaDto.DesdeFilaTotales(filaTotales)
                : new IncentivosPorVentasConsultarTotalRespuestaDto { Cumplimiento = "0%" };

            return this.Respuesta(
                RespuestaApi<IncentivosPorVentasConsultarTotalRespuestaDto>.Exito(
                    dto,
                    "Totales de incentivos por ventas obtenidos exitosamente"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar totales de incentivos por ventas");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar totales de incentivos por ventas");
            }

            return ManejarErrorGeneral(ex, "consultar totales de incentivos por ventas");
        }
    }

}
