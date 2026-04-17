using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Incentivos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Endpoints de incentivos por puntos (implementación en progreso: respuestas de ejemplo con DTOs definitivos).
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/incentivos-puntos")]
[Produces("application/json")]
public class IncentivosPuntosControlador : VentasControladorBase
{
    private readonly IConsultarIncentivosPuntosCasoDeUso _consultarIncentivosPuntosCasoDeUso;

    /// <summary>
    /// Inicializa el controlador con el caso de uso de incentivos por puntos.
    /// </summary>
    public IncentivosPuntosControlador(
        ILoggerPort loggerEventGrid,
        IConsultarIncentivosPuntosCasoDeUso consultarIncentivosPuntosCasoDeUso)
        : base(loggerEventGrid)
    {
        _consultarIncentivosPuntosCasoDeUso = consultarIncentivosPuntosCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPuntosCasoDeUso));
    }

    /// <summary>
    /// Resumen de puntos por mes calendario dentro del período solicitado.
    /// Con <c>pagina</c> y <c>tamanoPagina</c>, la paginación es por vendedor (<c>IdVendedor</c>): el total cuenta vendedores distintos y cada página devuelve todas las filas por mes de esos vendedores.
    /// </summary>
    [HttpPost("resumen-por-mes/consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<IncentivosPuntosResumenMesFilaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<IncentivosPuntosResumenMesFilaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarResumenPorMes(
        [FromBody] ConsultarIncentivosPuntosSolicitudDto? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarIncentivosPuntosSolicitudDto();
        if (request.Pagina.HasValue != request.TamanoPagina.HasValue)
        {
            return BadRequest("Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.");
        }

        if (request.Pagina.HasValue && request.TamanoPagina.HasValue)
        {
            request.PaginarResumenPorVendedor = true;
        }

        NormalizarCompania(request);

        if (ObtenerErrorValidacionPerfiles(request) is { } errorPerfilesResumen)
            return BadRequest(errorPerfilesResumen);

        try
        {
            var resultado = await _consultarIncentivosPuntosCasoDeUso
                .ConsultarResumenPorMesAsync(request, cancellationToken)
                .ConfigureAwait(false);
            return this.RespuestaDesdeRepositorio(resultado, "Resumen de incentivos por puntos (por mes) consultado exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar resumen incentivos por puntos por mes");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar resumen incentivos por puntos por mes");
            }

            return ManejarErrorGeneral(ex, "consultar resumen incentivos por puntos por mes");
        }
    }

    /// <summary>
    /// Detalle listado del período para múltiples personas. Los resultados se agrupan por <c>idVendedor</c> cuando el rango
    /// abarca varios meses (totales sumados, textos y listas fusionados según reglas del caso de uso).
    /// </summary>
    [HttpPost("detalle/consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<IncentivosPuntosDetalleListadoFilaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<IncentivosPuntosDetalleListadoFilaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarDetalleListado(
        [FromBody] ConsultarIncentivosPuntosSolicitudDto? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarIncentivosPuntosSolicitudDto();
        if (request.Pagina.HasValue != request.TamanoPagina.HasValue)
        {
            return BadRequest("Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.");
        }

        request.AgruparDetalleListadoPorVendedor = true;

        NormalizarCompania(request);

        if (ObtenerErrorValidacionPerfiles(request) is { } errorPerfilesListado)
            return BadRequest(errorPerfilesListado);

        try
        {
            var resultado = await _consultarIncentivosPuntosCasoDeUso
                .ConsultarDetalleListadoAsync(request, cancellationToken)
                .ConfigureAwait(false);
            return this.RespuestaDesdeRepositorio(resultado, "Detalle listado de incentivos por puntos consultado exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar detalle listado incentivos por puntos");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar detalle listado incentivos por puntos");
            }

            return ManejarErrorGeneral(ex, "consultar detalle listado incentivos por puntos");
        }
    }

    /// <summary>
    /// Detalle por una sola persona (vendedor o gerente). El rango puede abarcar varios meses; el resultado agrega filas como el listado agrupado por vendedor.
    /// </summary>
    [HttpPost("detalle-por-persona/consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<IncentivosPuntosDetallePorPersonaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<IncentivosPuntosDetallePorPersonaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarDetallePorPersona(
        [FromBody] ConsultarIncentivosPuntosSolicitudDto? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarIncentivosPuntosSolicitudDto();
        if (request.Pagina.HasValue != request.TamanoPagina.HasValue)
        {
            return BadRequest("Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.");
        }

        NormalizarCompania(request);

        if (ObtenerErrorValidacionPerfiles(request) is { } errorPerfilesPersona)
            return BadRequest(errorPerfilesPersona);

        try
        {
            var resultado = await _consultarIncentivosPuntosCasoDeUso
                .ConsultarDetallePorPersonaAsync(request, cancellationToken)
                .ConfigureAwait(false);
            return this.RespuestaDesdeRepositorio(resultado, "Detalle por persona de incentivos por puntos consultado exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar detalle por persona incentivos por puntos");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar detalle por persona incentivos por puntos");
            }

            return ManejarErrorGeneral(ex, "consultar detalle por persona incentivos por puntos");
        }
    }

    private static string? ObtenerErrorValidacionPerfiles(ConsultarIncentivosPuntosSolicitudDto request) =>
        IncentivosExportacionPerfilesValidador.ObtenerMensajeErrorSiInvalido(request.Perfiles);

    private static void NormalizarCompania(ConsultarIncentivosPuntosSolicitudDto request)
    {
        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }
    }
}
