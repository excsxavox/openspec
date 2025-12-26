using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Api.PuntosFinales.Menu.v1;

/// <summary>
/// Controlador para operaciones de menú
/// </summary>
[ApiController]
[Route("api/menu/v1")]
[Produces("application/json")]
public class MenuControlador : ControllerBase
{
    private readonly IObtenerMenuCompletoServicio _obtenerMenuCompletoServicio;
    private readonly ILogger<MenuControlador> _logger;

    public MenuControlador(
        IObtenerMenuCompletoServicio obtenerMenuCompletoServicio,
        ILogger<MenuControlador> logger)
    {
        _obtenerMenuCompletoServicio = obtenerMenuCompletoServicio;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene el menú completo con estructura jerárquica recursiva
    /// </summary>
    /// <returns>Lista de items de menú en formato jerárquico</returns>
    /// <response code="200">Menú obtenido exitosamente</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("menu")]
    [ProducesResponseType(typeof(RespuestaApi<List<MenuItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerMenuCompleto(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Obteniendo menú completo vía REST");

        try
        {
            var menu = await _obtenerMenuCompletoServicio.ObtenerMenuCompletoAsync(cancellationToken);

            return this.Ok(menu, "Menú obtenido exitosamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener menú completo");
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el menú completo");
        }
    }
}

