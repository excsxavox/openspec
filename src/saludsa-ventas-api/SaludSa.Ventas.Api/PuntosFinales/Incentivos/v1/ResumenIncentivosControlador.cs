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
/// Controlador para el reporte de incentivos internacional (delega en incentivos por puntos en base de datos).
/// Expone POST consultar con body plano.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/resumen-incentivos")]
[Produces("application/json")]
[Tags("Incentivos")]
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

        if (string.IsNullOrEmpty(request.IdCompania))
            request.IdCompania = request.CompaniaId;
        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
            request.CompaniaId = request.IdCompania;

        try
        {
            var resultado = await _consultarReporteIncentivosCasoDeUso
                .EjecutarAsync(request.CompaniaId, request.CodigoIncentivo, request, cancellationToken)
                .ConfigureAwait(false);

            return this.RespuestaDesdeRepositorio(resultado, "Reporte de incentivos consultado exitosamente");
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

}
