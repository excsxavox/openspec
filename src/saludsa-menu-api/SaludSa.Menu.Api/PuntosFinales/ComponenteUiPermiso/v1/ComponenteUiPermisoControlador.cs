using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Api.PuntosFinales.ComponenteUiPermiso.v1;

/// <summary>
/// Controlador para operaciones relacionadas con permisos de componentes UI
/// </summary>
[ApiController]
[Route("api/menu/componentes/v1")]
[Produces("application/json")]
public class ComponenteUiPermisoControlador : ControllerBase
{
    private readonly IComponenteUiPermisoServicio _componenteUiPermisoServicio;
    private readonly ILogger<ComponenteUiPermisoControlador> _logger;

    public ComponenteUiPermisoControlador(
        IComponenteUiPermisoServicio componenteUiPermisoServicio,
        ILogger<ComponenteUiPermisoControlador> logger)
    {
        _componenteUiPermisoServicio = componenteUiPermisoServicio;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene los permisos de un componente UI
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos del componente</returns>
    /// <response code="200">Permisos obtenidos exitosamente</response>
    /// <response code="404">Componente UI no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("{idComponenteUI}/permisos")]
    [ProducesResponseType(typeof(RespuestaApi<IEnumerable<ComponenteUiPermisoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPermisosPorComponente(
        Guid idComponenteUI, 
        CancellationToken cancellationToken)
    {
        try
        {
            var permisos = await _componenteUiPermisoServicio.ObtenerPermisosPorComponenteAsync(
                idComponenteUI, 
                cancellationToken);
            return this.Ok(permisos, "Permisos obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener permisos del componente UI: {IdComponenteUI}", idComponenteUI);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al obtener los permisos del componente");
        }
    }

    /// <summary>
    /// Asigna un permiso a un componente UI
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="dto">Datos del permiso a asignar</param>
    /// <param name="cancellationToken">Token de cancelación de la operación</param>
    /// <returns>Relación creada</returns>
    /// <response code="201">Permiso asignado exitosamente</response>
    /// <response code="400">Datos inválidos</response>
    /// <response code="404">Componente UI o Permiso no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("{idComponenteUI}/permisos")]
    [ProducesResponseType(typeof(RespuestaApi<ComponenteUiPermisoDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AsignarPermiso(
        Guid idComponenteUI, 
        [FromBody] AsignarPermisoAComponenteDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var usuarioAuditoria = User?.Identity?.Name ?? "Sistema";
            var relacion = await _componenteUiPermisoServicio.AsignarPermisoAsync(
                idComponenteUI, 
                dto, 
                usuarioAuditoria, 
                cancellationToken);
            return CreatedAtAction(
                nameof(ObtenerPermisosPorComponente),
                new { idComponenteUI },
                relacion);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al asignar permiso al componente UI: {IdComponenteUI}", idComponenteUI);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al asignar el permiso al componente");
        }
    }

    /// <summary>
    /// Desasigna un permiso de un componente UI
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="idPermiso">ID del permiso a desasignar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Confirmación de desasignación</returns>
    /// <response code="200">Permiso desasignado exitosamente</response>
    /// <response code="404">Relación no encontrada</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpDelete("{idComponenteUI}/permisos/{idPermiso}")]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DesasignarPermiso(
        Guid idComponenteUI, 
        Guid idPermiso,
        CancellationToken cancellationToken)
    {
        try
        {
            var usuarioAuditoria = User?.Identity?.Name ?? "Sistema";
            await _componenteUiPermisoServicio.DesasignarPermisoAsync(
                idComponenteUI, 
                idPermiso, 
                usuarioAuditoria, 
                cancellationToken);
            return this.Ok("Permiso desasignado exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al desasignar permiso del componente UI: {IdComponenteUI}, Permiso: {IdPermiso}", 
                    idComponenteUI, idPermiso);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al desasignar el permiso del componente");
        }
    }

    /// <summary>
    /// Actualiza el estado de permitido/denegado de un permiso en un componente
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="idPermiso">ID del permiso</param>
    /// <param name="permitido">Nuevo estado de permitido</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Relación actualizada</returns>
    /// <response code="200">Permiso actualizado exitosamente</response>
    /// <response code="404">Relación no encontrada</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPut("{idComponenteUI}/permisos/{idPermiso}")]
    [ProducesResponseType(typeof(RespuestaApi<ComponenteUiPermisoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarPermiso(
        Guid idComponenteUI, 
        Guid idPermiso,
        [FromBody] bool permitido,
        CancellationToken cancellationToken)
    {
        try
        {
            var usuarioAuditoria = User?.Identity?.Name ?? "Sistema";
            var relacion = await _componenteUiPermisoServicio.ActualizarPermisoAsync(
                idComponenteUI, 
                idPermiso, 
                permitido, 
                usuarioAuditoria, 
                cancellationToken);
            return this.Ok(relacion, "Permiso actualizado exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar permiso del componente UI: {IdComponenteUI}, Permiso: {IdPermiso}", 
                    idComponenteUI, idPermiso);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar el permiso del componente");
        }
    }
}

