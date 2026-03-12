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
/// Controlador para el reporte de incentivos (resumen orquestado).
/// Expone POST consultar con body plano. Delega toda la lógica en el caso de uso.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/resumen-incentivos")]
[Produces("application/json")]
public class ResumenIncentivosControlador : VentasControladorBase
{
    private readonly IConsultarReporteIncentivosCasoDeUso _consultarReporteIncentivosCasoDeUso;

    /// <summary>
    /// Inicializa el controlador inyectando el caso de uso de reporte de incentivos.
    /// </summary>
    public ResumenIncentivosControlador(
        ILoggerPort loggerEventGrid,
        IConsultarReporteIncentivosCasoDeUso consultarReporteIncentivosCasoDeUso)
        : base(loggerEventGrid)
    {
        _consultarReporteIncentivosCasoDeUso = consultarReporteIncentivosCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarReporteIncentivosCasoDeUso));
    }

    /// <summary>
    /// Consulta el reporte de incentivos. Si se envía uno de pagina/tamanoPagina, deben enviarse ambos.
    /// </summary>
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
            return BadRequest("Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.");

        var contexto = MapRequestToContexto(request);

        try
        {
            var resultado = await _consultarReporteIncentivosCasoDeUso
                .EjecutarAsync(request.CompaniaId, request.CodigoIncentivo, contexto, cancellationToken)
                .ConfigureAwait(false);

            return this.RespuestaDesdeRepositorio(resultado, "Reporte de incentivos consultado exitosamente");
        }
        catch (OperationCanceledException)
        {
            return BadRequest("Operación cancelada.");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar reporte de incentivos");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "consultar reporte de incentivos");
            return ManejarErrorGeneral(ex, "consultar reporte de incentivos");
        }
    }

    private static ContextoReporteIncentivosDto MapRequestToContexto(ConsultarReporteIncentivosRequest request)
    {
        return new ContextoReporteIncentivosDto
        {
            FechaInicio = request.FechaInicio,
            FechaFin = request.FechaFin,
            IdCompania = request.IdCompania ?? request.CompaniaId,
            IdLugar = request.IdLugar,
            Vendedores = request.Vendedores,
            Pagina = request.Pagina,
            TamanoPagina = request.TamanoPagina
        };
    }
}
