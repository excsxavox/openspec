using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Incentivos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Expone el resumen mensual de incentivos en modelo por ventas (sin orquestador Azure Function).
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/resumen-incentivos-ventas")]
[Route("api/ventas/v1/incentivos-ventas/resumen-por-mes")]
[Produces("application/json")]
[Tags("Incentivos")]
public class ResumenIncentivosVentasMensualControlador : VentasControladorBase
{
    private readonly IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso _consultarResumenIncentivosVentasPorPeriodoCasoDeUso;

    /// <summary>
    /// Constructor.
    /// </summary>
    public ResumenIncentivosVentasMensualControlador(
        ILoggerPort loggerEventGrid,
        IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso consultarResumenIncentivosVentasPorPeriodoCasoDeUso)
        : base(loggerEventGrid)
    {
        _consultarResumenIncentivosVentasPorPeriodoCasoDeUso = consultarResumenIncentivosVentasPorPeriodoCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarResumenIncentivosVentasPorPeriodoCasoDeUso));
    }

    /// <summary>
    /// Consulta el resumen mensual. Si se envía paginación, deben enviarse <c>pagina</c> y <c>tamanoPagina</c>.
    /// </summary>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ResumenIncentivosVentasMensualFilaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ResumenIncentivosVentasMensualFilaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Consultar(
        [FromBody] ConsultarResumenIncentivosVentasMensualRequest? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarResumenIncentivosVentasMensualRequest();

        if (request.Pagina.HasValue != request.TamanoPagina.HasValue)
            return BadRequest("Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.");

        var errorPerfiles = IncentivosExportacionPerfilesValidador.ObtenerMensajeErrorSiInvalido(request.Perfiles);
        if (errorPerfiles is not null)
            return BadRequest(errorPerfiles);

        var solicitud = new ConsultarResumenIncentivosVentasMensualSolicitudDto
        {
            IdCompania = request.IdCompania,
            FechaInicio = request.FechaInicio,
            FechaFin = request.FechaFin,
            Vendedores = request.Vendedores,
            Gerentes = request.Gerentes,
            Lugar = request.Lugar,
            CodigoPerfil = request.CodigoPerfil,
            Pagina = request.Pagina,
            TamanoPagina = request.TamanoPagina,
            CodigoIncentivoParametros = request.CodigoIncentivoParametros,
            Perfiles = request.Perfiles?.ToList()
        };

        try
        {
            var resultado = await _consultarResumenIncentivosVentasPorPeriodoCasoDeUso
                .EjecutarAsync(solicitud, cancellationToken)
                .ConfigureAwait(false);

            return this.RespuestaDesdeRepositorio(resultado, "Resumen mensual de incentivos por ventas consultado exitosamente");
        }
        catch (ValidacionDominioException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar resumen de incentivos por ventas");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "consultar resumen de incentivos por ventas");
            return ManejarErrorGeneral(ex, "consultar resumen de incentivos por ventas");
        }
    }
}
