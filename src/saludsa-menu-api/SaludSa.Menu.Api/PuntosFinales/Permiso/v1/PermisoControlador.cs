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

    /// <summary>
    /// Constructor del controlador
    /// </summary>
    /// <param name="permisoServicio">Servicio para operaciones con permisos</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public PermisoControlador(
        IPermisoServicio permisoServicio,
        ILogger<PermisoControlador> logger)
    {
        _permisoServicio = permisoServicio;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todos los permisos activos del sistema.
    /// </summary>
    /// <remarks>
    /// Retorna una lista completa de todos los permisos que están activos en el sistema.
    /// Los permisos inactivos no se incluyen en la respuesta.
    /// </remarks>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Permisos obtenidos exitosamente"
    /// - data: Lista de PermisoDto. Cada PermisoDto contiene:
    ///   - IdPermiso (Guid): ID único del permiso
    ///   - CodigoRecurso (string): Código del recurso
    ///   - NombreRecurso (string): Nombre del recurso
    ///   - CodigoAccion (string): Código de la acción
    ///   - NombreAccion (string): Nombre de la acción
    ///   - API (string?): API asociada (opcional)
    ///   - DescripcionPermiso (string?): Descripción del permiso (opcional)
    ///   - Activo (bool): Estado activo del permiso (siempre true en esta respuesta)
    /// - errors: null
    /// </returns>
    /// <response code="200">Permisos obtenidos exitosamente. Retorna RespuestaApi con lista de PermisoDto.</response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al obtener los permisos"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
    /// Obtiene un permiso específico por su ID.
    /// </summary>
    /// <remarks>
    /// Busca un permiso por su identificador único. Si el permiso existe pero está inactivo,
    /// aún se retornará en la respuesta.
    /// </remarks>
    /// <param name="idPermiso">ID único del permiso a obtener (Guid)</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Permiso obtenido exitosamente"
    /// - data: PermisoDto con:
    ///   - IdPermiso (Guid): ID único del permiso
    ///   - CodigoRecurso (string): Código del recurso
    ///   - NombreRecurso (string): Nombre del recurso
    ///   - CodigoAccion (string): Código de la acción
    ///   - NombreAccion (string): Nombre de la acción
    ///   - API (string?): API asociada (opcional)
    ///   - DescripcionPermiso (string?): Descripción del permiso (opcional)
    ///   - Activo (bool): Estado activo del permiso
    /// - errors: null
    /// </returns>
    /// <response code="200">Permiso obtenido exitosamente. Retorna RespuestaApi con PermisoDto.</response>
    /// <response code="404">Permiso no encontrado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: "Permiso no encontrado"
    /// - data: null
    /// - errors: null
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al obtener el permiso"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
    /// Obtiene todos los permisos asociados a un código de recurso específico.
    /// </summary>
    /// <remarks>
    /// Busca todos los permisos que están asociados al código de recurso proporcionado.
    /// Solo retorna permisos activos.
    /// </remarks>
    /// <param name="codigoRecurso">Código del recurso para filtrar los permisos (string)</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Permisos obtenidos exitosamente"
    /// - data: Lista de PermisoDto filtrados por código de recurso. Cada PermisoDto contiene:
    ///   - IdPermiso (Guid): ID único del permiso
    ///   - CodigoRecurso (string): Código del recurso (coincide con el parámetro de búsqueda)
    ///   - NombreRecurso (string): Nombre del recurso
    ///   - CodigoAccion (string): Código de la acción
    ///   - NombreAccion (string): Nombre de la acción
    ///   - API (string?): API asociada (opcional)
    ///   - DescripcionPermiso (string?): Descripción del permiso (opcional)
    ///   - Activo (bool): Estado activo del permiso (siempre true)
    /// - errors: null
    /// </returns>
    /// <response code="200">Permisos obtenidos exitosamente. Retorna RespuestaApi con lista de PermisoDto filtrados por código de recurso. La lista puede estar vacía si no hay permisos para ese recurso.</response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al obtener los permisos"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
    /// Crea un nuevo permiso en el sistema.
    /// </summary>
    /// <remarks>
    /// Crea un nuevo permiso con los datos proporcionados. El permiso se crea como activo por defecto.
    /// El usuario de auditoría se obtiene del token JWT o se usa "Sistema" si no está disponible.
    /// </remarks>
    /// <param name="dto">Datos del permiso a crear (CrearPermisoDto). Debe incluir:
    /// - CodigoRecurso (string requerido): Código identificador del recurso
    /// - NombreRecurso (string requerido): Nombre descriptivo del recurso
    /// - CodigoAccion (string requerido): Código identificador de la acción
    /// - NombreAccion (string requerido): Nombre descriptivo de la acción
    /// - API (string opcional): API asociada al permiso
    /// - DescripcionPermiso (string opcional): Descripción detallada del permiso
    /// </param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 201 Created que incluye:
    /// - success: true
    /// - statusCode: 201
    /// - message: Mensaje de confirmación
    /// - data: PermisoDto con el permiso creado, incluyendo:
    ///   - IdPermiso (Guid): ID único generado para el permiso
    ///   - CodigoRecurso (string): Código del recurso
    ///   - NombreRecurso (string): Nombre del recurso
    ///   - CodigoAccion (string): Código de la acción
    ///   - NombreAccion (string): Nombre de la acción
    ///   - API (string?): API asociada (si se proporcionó)
    ///   - DescripcionPermiso (string?): Descripción del permiso (si se proporcionó)
    ///   - Activo (bool): Estado activo (true por defecto)
    /// - errors: null
    /// </returns>
    /// <response code="201">Permiso creado exitosamente. Retorna RespuestaApi con PermisoDto en la propiedad data. El header Location contiene la URL para obtener el permiso creado.</response>
    /// <response code="400">Datos inválidos. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: "Error al crear el permiso"
    /// - data: null
    /// - errors: Lista de errores de validación específicos
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al crear el permiso"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
    /// Actualiza un permiso existente en el sistema.
    /// </summary>
    /// <remarks>
    /// Actualiza los datos de un permiso existente. No se puede cambiar el CodigoRecurso ni CodigoAccion,
    /// solo se pueden actualizar los campos descriptivos y opcionales.
    /// El usuario de auditoría se obtiene del token JWT o se usa "Sistema" si no está disponible.
    /// </remarks>
    /// <param name="idPermiso">ID único del permiso a actualizar (Guid)</param>
    /// <param name="dto">Datos actualizados del permiso (ActualizarPermisoDto). Puede incluir:
    /// - NombreRecurso (string requerido): Nuevo nombre del recurso
    /// - NombreAccion (string requerido): Nuevo nombre de la acción
    /// - API (string opcional): Nueva API asociada
    /// - DescripcionPermiso (string opcional): Nueva descripción del permiso
    /// </param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Permiso actualizado exitosamente"
    /// - data: PermisoDto con el permiso actualizado, incluyendo:
    ///   - IdPermiso (Guid): ID del permiso actualizado
    ///   - CodigoRecurso (string): Código del recurso (sin cambios)
    ///   - NombreRecurso (string): Nombre actualizado del recurso
    ///   - CodigoAccion (string): Código de la acción (sin cambios)
    ///   - NombreAccion (string): Nombre actualizado de la acción
    ///   - API (string?): API asociada actualizada
    ///   - DescripcionPermiso (string?): Descripción actualizada
    ///   - Activo (bool): Estado activo del permiso
    /// - errors: null
    /// </returns>
    /// <response code="200">Permiso actualizado exitosamente. Retorna RespuestaApi con PermisoDto actualizado en la propiedad data.</response>
    /// <response code="404">Permiso no encontrado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: "Permiso no encontrado"
    /// - data: null
    /// - errors: null
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al actualizar el permiso"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
    /// Elimina un permiso del sistema mediante soft delete (marcado como inactivo).
    /// </summary>
    /// <remarks>
    /// Realiza una eliminación lógica del permiso, marcándolo como inactivo en lugar de eliminarlo físicamente.
    /// El permiso seguirá existiendo en la base de datos pero no aparecerá en consultas de permisos activos.
    /// El usuario de auditoría se obtiene del token JWT o se usa "Sistema" si no está disponible.
    /// </remarks>
    /// <param name="idPermiso">ID único del permiso a eliminar (Guid)</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Permiso eliminado exitosamente"
    /// - data: null
    /// - errors: null
    /// </returns>
    /// <response code="200">Permiso eliminado exitosamente (soft delete). Retorna RespuestaApi con mensaje de confirmación.</response>
    /// <response code="404">Permiso no encontrado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: "Permiso no encontrado"
    /// - data: null
    /// - errors: null
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al eliminar el permiso"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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

