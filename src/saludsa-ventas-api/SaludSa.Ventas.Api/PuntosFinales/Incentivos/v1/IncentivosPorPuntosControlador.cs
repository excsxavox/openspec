using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// API de consulta de incentivos por puntos (reporte orquestado con <see cref="IConsultarReporteIncentivosCasoDeUso"/>).
/// <see cref="Consultar"/> devuelve filas (paginadas o completas); <see cref="ConsultarTotal"/> solo el conteo con los mismos filtros.
/// Misma semántica que <see cref="ResumenIncentivosControlador"/> con rutas dedicadas para el front.
/// El conteo por ventas y zonificación tipo Hunter expone <see cref="IncentivosPorVentasControlador"/>.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/incentivos-por-puntos")]
[Produces("application/json")]
[Tags("Incentivos")]
public class IncentivosPorPuntosControlador : VentasControladorBase
{
    private readonly IConsultarReporteIncentivosCasoDeUso _consultarReporteIncentivosCasoDeUso;

    /// <summary>
    /// Inicializa el controlador con el caso de uso de reporte de incentivos.
    /// </summary>
    /// <param name="loggerEventGrid">Logger de eventos.</param>
    /// <param name="consultarReporteIncentivosCasoDeUso">Caso de uso de reporte orquestado.</param>
    public IncentivosPorPuntosControlador(
        ILoggerPort loggerEventGrid,
        IConsultarReporteIncentivosCasoDeUso consultarReporteIncentivosCasoDeUso)
        : base(loggerEventGrid)
    {
        _consultarReporteIncentivosCasoDeUso = consultarReporteIncentivosCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarReporteIncentivosCasoDeUso));
    }

    /// <summary>
    /// Consulta incentivos por modelo de puntos (reporte). Si se envía uno de <c>pagina</c>/<c>tamanoPagina</c>, deben enviarse ambos.
    /// </summary>
    /// <param name="request">Contexto del reporte, compañía e incentivo.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Filas del reporte paginadas o lista completa.</returns>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<Dictionary<string, object?>>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<Dictionary<string, object?>>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Consultar(
        [FromBody] ConsultarReporteIncentivosRequest? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarReporteIncentivosRequest();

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

        try
        {
            var resultado = await _consultarReporteIncentivosCasoDeUso
                .EjecutarAsync(request.CompaniaId, request.CodigoIncentivo, request, cancellationToken)
                .ConfigureAwait(false);

            return this.RespuestaDesdeRepositorio(resultado, "Incentivos por puntos consultados exitosamente");
        }
        catch (ValidacionDominioException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar incentivos por puntos");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar incentivos por puntos");
            }

            return ManejarErrorGeneral(ex, "consultar incentivos por puntos");
        }
    }

    /// <summary>
    /// Obtiene solo el total de registros del reporte con los mismos filtros que <see cref="Consultar"/>; ignora <c>pagina</c> y <c>tamanoPagina</c> del cuerpo.
    /// </summary>
    /// <param name="request">Mismo cuerpo que <see cref="Consultar"/> (compañía, incentivo, fechas, filtros).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><see cref="IncentivosPorPuntosConsultarTotalRespuestaDto"/> con <c>totalRegistros</c>.</returns>
    [HttpPost("consultar-total")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosPorPuntosConsultarTotalRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarTotal(
        [FromBody] ConsultarReporteIncentivosRequest? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarReporteIncentivosRequest();

        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }

        var contextoSinPaginacion = ClonarSolicitudSinPaginacion(request);

        try
        {
            var resultado = await _consultarReporteIncentivosCasoDeUso
                .EjecutarAsync(contextoSinPaginacion.CompaniaId, contextoSinPaginacion.CodigoIncentivo, contextoSinPaginacion, cancellationToken)
                .ConfigureAwait(false);

            var total = resultado.TotalRegistros ?? resultado.Datos.Count;
            var salida = new IncentivosPorPuntosConsultarTotalRespuestaDto { TotalRegistros = total };

            return this.Respuesta(
                RespuestaApi<IncentivosPorPuntosConsultarTotalRespuestaDto>.Exito(
                    salida,
                    "Total de incentivos por puntos obtenido exitosamente"));
        }
        catch (ValidacionDominioException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar total de incentivos por puntos");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar total de incentivos por puntos");
            }

            return ManejarErrorGeneral(ex, "consultar total de incentivos por puntos");
        }
    }

    /// <summary>
    /// Copia la solicitud para ejecutar el caso de uso sin paginación (el total debe reflejar el universo filtrado al completo).
    /// </summary>
    private static ConsultarReporteIncentivosRequest ClonarSolicitudSinPaginacion(ConsultarReporteIncentivosRequest origen)
    {
        return new ConsultarReporteIncentivosRequest
        {
            FechaInicio = origen.FechaInicio,
            FechaFin = origen.FechaFin,
            IdCompania = origen.IdCompania,
            IdTenant = origen.IdTenant,
            IdLugar = origen.IdLugar == null ? null : origen.IdLugar.ToList(),
            CodigoPerfil = origen.CodigoPerfil,
            Vendedores = origen.Vendedores == null ? null : origen.Vendedores.ToList(),
            Gerentes = origen.Gerentes == null ? null : origen.Gerentes.ToList(),
            CompaniaId = origen.CompaniaId,
            CodigoIncentivo = origen.CodigoIncentivo,
            Pagina = null,
            TamanoPagina = null
        };
    }
}
