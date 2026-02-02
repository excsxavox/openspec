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

    /// <summary>
    /// Constructor del controlador
    /// </summary>
    /// <param name="componenteUiPermisoServicio">Servicio para operaciones con permisos de componentes</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ComponenteUiPermisoControlador(
        IComponenteUiPermisoServicio componenteUiPermisoServicio,
        ILogger<ComponenteUiPermisoControlador> logger)
    {
        _componenteUiPermisoServicio = componenteUiPermisoServicio;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todos los permisos asociados a un componente UI específico.
    /// </summary>
    /// <remarks>
    /// Retorna la lista de permisos que están relacionados con el componente UI especificado.
    /// Incluye información del permiso completo y el estado de la relación (permitido/denegado).
    /// </remarks>
    /// <param name="idComponenteUI">ID único del componente UI (Guid)</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Permisos obtenidos exitosamente"
    /// - data: Lista de ComponenteUiPermisoDto. Cada ComponenteUiPermisoDto contiene:
    ///   - IdComponenteUiPermiso (Guid): ID de la relación componente-permiso
    ///   - IdComponenteUI (Guid): ID del componente UI
    ///   - IdPermiso (Guid): ID del permiso asociado
    ///   - Permitido (bool): Indica si el permiso está permitido (true) o denegado (false)
    ///   - Activo (bool): Estado activo de la relación
    ///   - Permiso (PermisoDto?): Objeto completo del permiso con todos sus datos (opcional)
    /// - errors: null
    /// </returns>
    /// <response code="200">Permisos obtenidos exitosamente. Retorna RespuestaApi con lista de ComponenteUiPermisoDto. La lista puede estar vacía si el componente no tiene permisos asociados.</response>
    /// <response code="404">Componente UI no encontrado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: "Componente UI no encontrado"
    /// - data: null
    /// - errors: null
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al obtener los permisos del componente"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
    /// Asigna un permiso a un componente UI, creando la relación entre ambos.
    /// </summary>
    /// <remarks>
    /// Crea una nueva relación entre un componente UI y un permiso, especificando si el permiso
    /// está permitido o denegado para ese componente. Si la relación ya existe, puede actualizarse.
    /// El usuario de auditoría se obtiene del token JWT o se usa "Sistema" si no está disponible.
    /// </remarks>
    /// <param name="idComponenteUI">ID único del componente UI (Guid)</param>
    /// <param name="dto">Datos del permiso a asignar (AsignarPermisoAComponenteDto). Debe incluir:
    /// - IdPermiso (Guid requerido): ID del permiso a asignar
    /// - Permitido (bool requerido): true si el permiso está permitido, false si está denegado
    /// </param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 201 Created que incluye:
    /// - success: true
    /// - statusCode: 201
    /// - message: Mensaje de confirmación
    /// - data: ComponenteUiPermisoDto con la relación creada, incluyendo:
    ///   - IdComponenteUiPermiso (Guid): ID único de la relación creada
    ///   - IdComponenteUI (Guid): ID del componente UI
    ///   - IdPermiso (Guid): ID del permiso asignado
    ///   - Permitido (bool): Estado de permitido/denegado
    ///   - Activo (bool): Estado activo de la relación (true por defecto)
    ///   - Permiso (PermisoDto?): Objeto completo del permiso (opcional)
    /// - errors: null
    /// </returns>
    /// <response code="201">Permiso asignado exitosamente. Retorna RespuestaApi con ComponenteUiPermisoDto en la propiedad data. El header Location contiene la URL para obtener los permisos del componente.</response>
    /// <response code="400">Datos inválidos. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: "Error al asignar el permiso al componente"
    /// - data: null
    /// - errors: Lista de errores de validación específicos
    /// </response>
    /// <response code="404">Componente UI o Permiso no encontrado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: "Componente UI o Permiso no encontrado"
    /// - data: null
    /// - errors: null
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al asignar el permiso al componente"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
    /// Desasigna un permiso de un componente UI, eliminando la relación entre ambos.
    /// </summary>
    /// <remarks>
    /// Realiza una eliminación lógica (soft delete) de la relación entre el componente UI y el permiso.
    /// La relación se marca como inactiva pero no se elimina físicamente de la base de datos.
    /// El usuario de auditoría se obtiene del token JWT o se usa "Sistema" si no está disponible.
    /// </remarks>
    /// <param name="idComponenteUI">ID único del componente UI (Guid)</param>
    /// <param name="idPermiso">ID único del permiso a desasignar (Guid)</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Permiso desasignado exitosamente"
    /// - data: null
    /// - errors: null
    /// </returns>
    /// <response code="200">Permiso desasignado exitosamente (soft delete). Retorna RespuestaApi con mensaje de confirmación.</response>
    /// <response code="404">Relación no encontrada. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: "Relación no encontrada"
    /// - data: null
    /// - errors: null
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al desasignar el permiso del componente"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
    /// Actualiza el estado de permitido/denegado de un permiso en un componente UI.
    /// </summary>
    /// <remarks>
    /// Modifica el estado de la relación entre un componente UI y un permiso, cambiando si el permiso
    /// está permitido o denegado para ese componente. La relación debe existir previamente.
    /// El usuario de auditoría se obtiene del token JWT o se usa "Sistema" si no está disponible.
    /// </remarks>
    /// <param name="idComponenteUI">ID único del componente UI (Guid)</param>
    /// <param name="idPermiso">ID único del permiso (Guid)</param>
    /// <param name="permitido">Nuevo estado de permitido (bool): true para permitir, false para denegar</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Permiso actualizado exitosamente"
    /// - data: ComponenteUiPermisoDto con la relación actualizada, incluyendo:
    ///   - IdComponenteUiPermiso (Guid): ID de la relación
    ///   - IdComponenteUI (Guid): ID del componente UI
    ///   - IdPermiso (Guid): ID del permiso
    ///   - Permitido (bool): Nuevo estado de permitido/denegado
    ///   - Activo (bool): Estado activo de la relación
    ///   - Permiso (PermisoDto?): Objeto completo del permiso (opcional)
    /// - errors: null
    /// </returns>
    /// <response code="200">Permiso actualizado exitosamente. Retorna RespuestaApi con ComponenteUiPermisoDto actualizado en la propiedad data.</response>
    /// <response code="404">Relación no encontrada. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: "Relación no encontrada"
    /// - data: null
    /// - errors: null
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al actualizar el permiso del componente"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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

