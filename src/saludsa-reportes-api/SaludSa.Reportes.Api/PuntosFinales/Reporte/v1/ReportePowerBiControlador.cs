using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Reporte.v1;

/// <summary>
/// Endpoints para obtener tokens de embed de Power BI (App Owns Data).
/// </summary>
[ApiController]
[Authorize]
[Route("api/reportes/v1/powerbi")]
[Produces("application/json", "text/html")]
public class ReportePowerBiControlador : ControllerBase
{
    private const string MensajeErrorPowerBiGenerico =
        "Error al generar el token de Power BI. Verifique que el Service Principal tenga acceso al workspace.";

    private readonly IObtenerEmbedTokenPowerBiCasoDeUso _casoDeUso;
    private readonly ILoggerPort _logger;
    private readonly IWebHostEnvironment _entorno;

    /// <summary>
    /// Inicializa el controlador con el caso de uso de embed.
    /// </summary>
    public ReportePowerBiControlador(
        IObtenerEmbedTokenPowerBiCasoDeUso casoDeUso,
        ILoggerPort logger,
        IWebHostEnvironment entorno)
    {
        _casoDeUso = casoDeUso ?? throw new ArgumentNullException(nameof(casoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _entorno = entorno ?? throw new ArgumentNullException(nameof(entorno));
    }

    /// <summary>
    /// Genera el embed token y la URL para incrustar un reporte Power BI en el frontend.
    /// </summary>
    /// <param name="reporteKey">
    /// Clave del reporte. Valores válidos:
    /// - adm_indicadores
    /// - grc_indicadores
    /// - ven_indicadores
    /// </param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>EmbedUrl, EmbedToken, ReportId y fecha de expiración.</returns>
    /// <response code="200">Token generado exitosamente.</response>
    /// <response code="400">Clave de reporte inválida.</response>
    /// <response code="401">No autenticado.</response>
    /// <response code="404">Reporte no encontrado en la configuración.</response>
    /// <response code="500">Error al comunicarse con Power BI.</response>
    [HttpGet("embed/{reporteKey}")]
    [ProducesResponseType(typeof(RespuestaApi<PowerBiEmbedDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<PowerBiEmbedDto>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi<PowerBiEmbedDto>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerEmbedToken(string reporteKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reporteKey))
            return BadRequest(RespuestaApi<PowerBiEmbedDto>.Error(400, "El parámetro reporteKey es requerido.", new List<string>()));

        try
        {
                var resultado = await _casoDeUso.EjecutarAsync(reporteKey.Trim().ToLowerInvariant(), cancellationToken);

                var viewUrl = $"{Request.Scheme}://{Request.Host}/api/reportes/v1/powerbi/ver/{Uri.EscapeDataString(reporteKey.Trim().ToLowerInvariant())}";
                var dtoConViewUrl = new PowerBiEmbedDto
                {
                    EmbedUrl   = resultado.EmbedUrl,
                    EmbedToken = resultado.EmbedToken,
                    ReportId   = resultado.ReportId,
                    Expiration = resultado.Expiration,
                    ViewUrl    = viewUrl
                };

                return Ok(RespuestaApi<PowerBiEmbedDto>.Exito(dtoConViewUrl));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(RespuestaApi<PowerBiEmbedDto>.Error(404, ex.Message, new List<string>()));
        }
        catch (Exception ex)
        {
            _logger.Error("Error al generar el token de Power BI", ex,
                new Dictionary<string, string> { { "ReporteKey", reporteKey } });
            var mensaje = _entorno.IsDevelopment()
                ? ex.Message
                : MensajeErrorPowerBiGenerico;
            return StatusCode(StatusCodes.Status500InternalServerError,
                RespuestaApi<PowerBiEmbedDto>.Error(500, mensaje, new List<string>()));
        }
    }

    /// <summary>
    /// Visualiza un reporte Power BI directamente en el navegador.
    /// Este endpoint es público y no requiere token de autenticación.
    /// </summary>
    /// <param name="reporteKey">
    /// Clave del reporte. Valores válidos:
    /// - adm_indicadores
    /// - grc_indicadores
    /// - ven_indicadores
    /// </param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Página HTML con el reporte Power BI embebido.</returns>
    /// <response code="200">Página HTML generada exitosamente.</response>
    /// <response code="404">Reporte no encontrado en la configuración.</response>
    /// <response code="500">Error al comunicarse con Power BI.</response>
    [HttpGet("ver/{reporteKey}")]
    [AllowAnonymous]
    [Produces("text/html")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> VerReporte(string reporteKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reporteKey))
            return BadRequest("El parámetro reporteKey es requerido.");

        try
        {
            var resultado = await _casoDeUso.EjecutarAsync(reporteKey.Trim().ToLowerInvariant(), cancellationToken);
            var html = _casoDeUso.GenerarPaginaHtml(resultado);
            return Content(html, "text/html");
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Error al visualizar el reporte de Power BI", ex,
                new Dictionary<string, string> { { "ReporteKey", reporteKey } });
            return StatusCode(StatusCodes.Status500InternalServerError,
                "Error al generar el token de Power BI. Verifique que el Service Principal tenga acceso al workspace.");
        }
    }
}
