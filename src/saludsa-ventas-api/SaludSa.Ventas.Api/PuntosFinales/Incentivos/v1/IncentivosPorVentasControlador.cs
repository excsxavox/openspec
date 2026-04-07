using System.Text.Json;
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
/// API de consulta de incentivos por ventas en modelo Hunter: conteo mensual por <c>Ventas</c> y <c>ZonificacionVenta</c>
/// (misma tubería que <see cref="IncentivosPorAgenciaControlador"/> cuando <c>idAffinity</c> o <c>idTenant</c> numérico es distinto de 9).
/// <see cref="Consultar"/> devuelve la tabla completa; <see cref="ConsultarTotal"/> solo la fila <c>TOTALES</c> (conteos para cabecera/resumen).
/// No aplica flujo internacional (IdAffinity 9: CUB/digitalización); para eso use incentivos por agencia o por puntos.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/incentivos-por-ventas")]
[Produces("application/json")]
[Tags("Incentivos")]
public class IncentivosPorVentasControlador : VentasControladorBase
{
    private const string MensajeExclusivoFlujoHunter =
        "Este endpoint solo aplica al flujo Hunter (conteo de ventas por zonificación). " +
        "Indique idAffinity o idTenant numérico distinto de 9. Para el flujo internacional (puntos, CUB, digitalización) use POST api/ventas/v1/incentivos-por-agencia.";

    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;

    /// <summary>
    /// Inicializa el controlador con el caso de uso de incentivos por agencia (rama Hunter).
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
    /// Consulta incentivos por ventas (Hunter). Cuerpo igual que <see cref="IncentivosPorAgenciaControlador.Consultar"/>:
    /// sponsor, fechas, periodo, filtros geográficos y opcionalmente <c>filtrosDinamicos</c>.
    /// </summary>
    /// <param name="request">Filtros de la consulta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>
    /// <see cref="IncentivosPorVentasConsultarRespuestaDto"/> con <c>ciudad</c>, <c>departamento</c> (desde filtros) y tabla mensual/totales.
    /// </returns>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosPorVentasConsultarRespuestaDto>), StatusCodes.Status200OK)]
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

        if (IncentivosPorAgenciaFlujoClienteHelper.EsFlujoTablaInternacionalIdAffinityNueve(request))
        {
            return BadRequest(MensajeExclusivoFlujoHunter);
        }

        try
        {
            var salida = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(request, cancellationToken)
                .ConfigureAwait(false);

            var respuesta = MapearConsultarPorVentasRespuesta(salida, request);

            return this.Respuesta(
                RespuestaApi<IncentivosPorVentasConsultarRespuestaDto>.Exito(
                    respuesta,
                    "Incentivos por ventas (Hunter) consultados exitosamente"));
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
    /// </summary>
    /// <param name="request">Mismos filtros que <see cref="Consultar"/>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><see cref="IncentivosPorVentasConsultarTotalRespuestaDto"/> dentro de <see cref="RespuestaApi{T}"/>.</returns>
    [HttpPost("consultar-total")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosPorVentasConsultarTotalRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarTotal(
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

        if (IncentivosPorAgenciaFlujoClienteHelper.EsFlujoTablaInternacionalIdAffinityNueve(request))
        {
            return BadRequest(MensajeExclusivoFlujoHunter);
        }

        var solicitudSinPaginacion = ClonarSolicitudSinPaginacion(request);

        try
        {
            var salida = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudSinPaginacion, cancellationToken)
                .ConfigureAwait(false);

            var filaTotales = ObtenerFilaTotales(salida.Filas);
            var dto = filaTotales != null
                ? IncentivosPorVentasConsultarTotalRespuestaDto.DesdeFilaTotales(filaTotales)
                : new IncentivosPorVentasConsultarTotalRespuestaDto { Cumplimiento = "0%" };

            return this.Respuesta(
                RespuestaApi<IncentivosPorVentasConsultarTotalRespuestaDto>.Exito(
                    dto,
                    "Totales de incentivos por ventas (Hunter) obtenidos exitosamente"));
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

    private static IncentivosPorVentasConsultarRespuestaDto MapearConsultarPorVentasRespuesta(
        ConsultarIncentivosPorAgenciaConsultaSalidaDto salida,
        ConsultarIncentivosPorAgenciaRequest solicitud)
    {
        ArgumentNullException.ThrowIfNull(salida);
        ArgumentNullException.ThrowIfNull(solicitud);

        var (ciudad, departamento) = IncentivosPorVentasConsultaEtiquetasGeografiaHelper.ResolverCiudadYDepartamentoDesdeSolicitud(solicitud);
        return new IncentivosPorVentasConsultarRespuestaDto
        {
            Filas = salida.Filas,
            VentasPrimeraCuotaCubPorPeriodo = salida.VentasPrimeraCuotaCubPorPeriodo,
            DistribucionPrimeraCuotaCubPorZona = salida.DistribucionPrimeraCuotaCubPorZona,
            Paginado = salida.Paginado,
            Ciudad = ciudad,
            Departamento = departamento
        };
    }

    private static ConsultarIncentivosPorAgenciaRequest ClonarSolicitudSinPaginacion(ConsultarIncentivosPorAgenciaRequest origen)
    {
        return new ConsultarIncentivosPorAgenciaRequest
        {
            IdTenant = origen.IdTenant,
            IdAffinity = origen.IdAffinity,
            Periodo = origen.Periodo,
            TipoPeriodo = origen.TipoPeriodo,
            IdLugar = origen.IdLugar?.ToList(),
            Region = origen.Region?.ToList(),
            Zona = origen.Zona?.ToList(),
            Agencia = origen.Agencia?.ToList(),
            SeleccionadoTodos = origen.SeleccionadoTodos?.ToList(),
            FechaInicio = origen.FechaInicio,
            FechaFin = origen.FechaFin,
            IdCompania = origen.IdCompania,
            CompaniaId = origen.CompaniaId,
            FiltrosDinamicos = origen.FiltrosDinamicos == null
                ? null
                : new Dictionary<string, JsonElement>(origen.FiltrosDinamicos),
            Pagina = null,
            TamanoPagina = null
        };
    }

    private static FilaTablaIncentivosPorAgenciaDto? ObtenerFilaTotales(List<FilaTablaIncentivosPorAgenciaDto> filas)
    {
        if (filas == null || filas.Count == 0)
        {
            return null;
        }

        var directa = filas.FirstOrDefault(f => f.EsFilaTotales);
        if (directa != null)
        {
            return directa;
        }

        var mensuales = filas.Where(f => !f.EsFilaTotales).ToList();
        if (mensuales.Count == 0)
        {
            return null;
        }

        var copia = new List<FilaTablaIncentivosPorAgenciaDto>(mensuales);
        IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(copia);
        return copia.FirstOrDefault(f => f.EsFilaTotales);
    }
}
