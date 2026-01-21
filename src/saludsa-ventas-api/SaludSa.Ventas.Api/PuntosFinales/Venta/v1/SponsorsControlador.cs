using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para gestionar sponsors (patrocinadores)
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class SponsorsControlador : ControllerBase
{
    private readonly ILoggerPort _loggerEventGrid;

    public SponsorsControlador(ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene la lista de sponsors disponibles
    /// </summary>
    /// <returns>Lista de sponsors con su información básica</returns>
    [HttpGet("sponsors")]
    [ProducesResponseType(typeof(RespuestaApi<List<SponsorDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerSponsors(CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de sponsors", new Dictionary<string, string>
            {
                { "Accion", "ObtenerSponsors" }
            });

            // TODO: Aquí deberías obtener los sponsors desde tu repositorio o servicio
            // Por ahora, ejemplo con datos mock
            var sponsors = new List<SponsorDto>
            {
                new SponsorDto("todos", "Todos", "TODOS", true),
                new SponsorDto("banco-internacional", "Banco Internacional", "BI", true),
                new SponsorDto("produbanco", "Produbanco", "PRO", true),
                new SponsorDto("banco-pichincha", "Banco Pichincha", "BP", true),
                new SponsorDto("hunter", "Hunter", "HUN", true),
                new SponsorDto("gea", "GEA", "GEA", true)
            };

            return this.Ok(sponsors, "Sponsors obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener sponsors",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener sponsors");
        }
    }
}
