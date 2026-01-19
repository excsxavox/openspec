using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Api.PuntosFinales.Permiso.v1;

/// <summary>
/// Controlador para operaciones relacionadas con permisos
/// </summary>
[ApiController]
[Route("api/menu/permisos/v1")]
[Produces("application/json")]
public class PermisoControlador : ControllerBase
{
    private readonly IPermisoServicio _permisoServicio;
    private readonly ILogger<PermisoControlador> _logger;

    public PermisoControlador(
        IPermisoServicio permisoServicio,
        ILogger<PermisoControlador> logger)
    {
        _permisoServicio = permisoServicio;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todos los permisos activos
    /// </summary>
    /// <returns>Lista de permisos</returns>
    /// <response code="200">Permisos obtenidos exitosamente</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<IEnumerable<PermisoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerTodos(CancellationToken cancellationToken)
    {
        try
        {
            var permisos = await _permisoServicio.ObtenerTodosAsync(cancellationToken);
            return this.Ok(permisos, "Permisos obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener permisos");
            }
            return this.ErrorDesdeExcepcion(ex, "Error al obtener los permisos");
        }
    }

    /// <summary>
    /// Obtiene un permiso por su ID
    /// </summary>
    /// <param name="idPermiso">ID del permiso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Permiso encontrado</returns>
    /// <response code="200">Permiso obtenido exitosamente</response>
    /// <response code="404">Permiso no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("{idPermiso}")]
    [ProducesResponseType(typeof(RespuestaApi<PermisoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPorId(Guid idPermiso, CancellationToken cancellationToken)
    {
        try
        {
            var permiso = await _permisoServicio.ObtenerPorIdAsync(idPermiso, cancellationToken);
            if (permiso == null)
            {
                return this.NotFound("Permiso no encontrado");
            }
            return this.Ok(permiso, "Permiso obtenido exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener permiso por ID: {IdPermiso}", idPermiso);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el permiso");
        }
    }

    /// <summary>
    /// Obtiene permisos por código de recurso
    /// </summary>
    /// <param name="codigoRecurso">Código del recurso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos del recurso</returns>
    /// <response code="200">Permisos obtenidos exitosamente</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("recurso/{codigoRecurso}")]
    [ProducesResponseType(typeof(RespuestaApi<IEnumerable<PermisoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPorCodigoRecurso(string codigoRecurso, CancellationToken cancellationToken)
    {
        try
        {
            var permisos = await _permisoServicio.ObtenerPorCodigoRecursoAsync(codigoRecurso, cancellationToken);
            return this.Ok(permisos, "Permisos obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener permisos por código de recurso: {CodigoRecurso}", codigoRecurso);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al obtener los permisos");
        }
    }

    /// <summary>
    /// Crea un nuevo permiso
    /// </summary>
    /// <param name="dto">Datos del permiso a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Permiso creado</returns>
    /// <response code="201">Permiso creado exitosamente</response>
    /// <response code="400">Datos inválidos</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<PermisoDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Crear([FromBody] CrearPermisoDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var usuarioAuditoria = User?.Identity?.Name ?? "Sistema";
            var permiso = await _permisoServicio.CrearAsync(dto, usuarioAuditoria, cancellationToken);
            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { idPermiso = permiso.IdPermiso },
                permiso);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear permiso");
            }
            return this.ErrorDesdeExcepcion(ex, "Error al crear el permiso");
        }
    }

    /// <summary>
    /// Actualiza un permiso existente
    /// </summary>
    /// <param name="idPermiso">ID del permiso a actualizar</param>
    /// <param name="dto">Datos actualizados del permiso</param>
    /// <param name="cancellationToken">Token de cancelación de la operación</param>
    /// <returns>Permiso actualizado</returns>
    /// <response code="200">Permiso actualizado exitosamente</response>
    /// <response code="404">Permiso no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPut("{idPermiso}")]
    [ProducesResponseType(typeof(RespuestaApi<PermisoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Actualizar(Guid idPermiso, [FromBody] ActualizarPermisoDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var usuarioAuditoria = User?.Identity?.Name ?? "Sistema";
            var permiso = await _permisoServicio.ActualizarAsync(idPermiso, dto, usuarioAuditoria, cancellationToken);
            return this.Ok(permiso, "Permiso actualizado exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar permiso: {IdPermiso}", idPermiso);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar el permiso");
        }
    }

    /// <summary>
    /// Elimina un permiso (soft delete)
    /// </summary>
    /// <param name="idPermiso">ID del permiso a eliminar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Confirmación de eliminación</returns>
    /// <response code="200">Permiso eliminado exitosamente</response>
    /// <response code="404">Permiso no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpDelete("{idPermiso}")]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Eliminar(Guid idPermiso, CancellationToken cancellationToken)
    {
        try
        {
            var usuarioAuditoria = User?.Identity?.Name ?? "Sistema";
            await _permisoServicio.EliminarAsync(idPermiso, usuarioAuditoria, cancellationToken);
            return this.Ok("Permiso eliminado exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al eliminar permiso: {IdPermiso}", idPermiso);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al eliminar el permiso");
        }
    }
}

