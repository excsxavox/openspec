using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Contratos;

namespace SaludSa.Perfil.Api.PuntosFinales.Perfil.v1;

/// <summary>
/// Controlador para operaciones relacionadas con el perfil del usuario
/// </summary>
[ApiController]
[ValidarPaginacion] // Valida automáticamente los parámetros de paginación en todos los endpoints
[Route("api/perfil/v1")]
[Produces("application/json")]
public class PerfilControlador : ControllerBase
{
    private readonly ObtenerMenuUsuarioCasoDeUso _obtenerMenuCasoDeUso;
    private readonly ListarPerfilesCasoDeUso _listarPerfilesCasoDeUso;
    private readonly BuscarPerfilesCasoDeUso _buscarPerfilesCasoDeUso;
    private readonly ObtenerPerfilPorIdCasoDeUso _obtenerPerfilPorIdCasoDeUso;
    private readonly CrearPerfilCasoDeUso _crearPerfilCasoDeUso;
    private readonly ActualizarPerfilCasoDeUso _actualizarPerfilCasoDeUso;
    private readonly CambiarEstadoPerfilCasoDeUso _cambiarEstadoPerfilCasoDeUso;
    private readonly ILogger<PerfilControlador> _logger;

    // Constantes para literales repetidos (S1192)
    private const string MensajeErrorValidacion = "Error de validación";

    public PerfilControlador(
        ObtenerMenuUsuarioCasoDeUso obtenerMenuCasoDeUso,
        ListarPerfilesCasoDeUso listarPerfilesCasoDeUso,
        BuscarPerfilesCasoDeUso buscarPerfilesCasoDeUso,
        ObtenerPerfilPorIdCasoDeUso obtenerPerfilPorIdCasoDeUso,
        CrearPerfilCasoDeUso crearPerfilCasoDeUso,
        ActualizarPerfilCasoDeUso actualizarPerfilCasoDeUso,
        CambiarEstadoPerfilCasoDeUso cambiarEstadoPerfilCasoDeUso,
        ILogger<PerfilControlador> logger)
    {
        _obtenerMenuCasoDeUso = obtenerMenuCasoDeUso;
        _listarPerfilesCasoDeUso = listarPerfilesCasoDeUso;
        _buscarPerfilesCasoDeUso = buscarPerfilesCasoDeUso;
        _obtenerPerfilPorIdCasoDeUso = obtenerPerfilPorIdCasoDeUso;
        _crearPerfilCasoDeUso = crearPerfilCasoDeUso;
        _actualizarPerfilCasoDeUso = actualizarPerfilCasoDeUso;
        _cambiarEstadoPerfilCasoDeUso = cambiarEstadoPerfilCasoDeUso;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene el menú completo del usuario autenticado basado en su perfil
    /// </summary>
    /// <remarks>
    /// Obtiene el ID del usuario desde el token JWT.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <response code="200">Menú obtenido exitosamente</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="404">No se encontró perfil activo para el usuario</response>
    [HttpGet("mi-menu")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerMiMenu(CancellationToken cancellationToken)
    {
        try
        {
            // Obtener ID del usuario desde el token JWT
            var idUsuario = User.ObtenerIdUsuario();

            var resultado = await _obtenerMenuCasoDeUso.EjecutarAsync(idUsuario, cancellationToken);

            return this.Ok(resultado, "Menú obtenido exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Acceso no autorizado al obtener menú");
            }
            return this.BadRequest("Token inválido o no proporcionado", ex.Message);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener menú del usuario");
            }
            return this.InternalServerError("Error al obtener el menú. Intente nuevamente.");
        }
    }

    /// <summary>
    /// Lista los perfiles del sistema con paginación opcional y filtro por compañía.
    /// Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía</param>
    /// <param name="pagina">Número de página (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de perfiles paginada o sin paginación según corresponda</returns>
    /// <response code="200">Lista de perfiles obtenida exitosamente</response>
    /// <response code="400">Error de validación en los parámetros de paginación</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("perfiles")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<PerfilItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<PerfilItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ListarPerfiles(
        [FromQuery] Guid? idCompania = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Un solo método que determina automáticamente si debe paginar o no
            var respuestaRepositorio = await _listarPerfilesCasoDeUso.EjecutarAsync(
                idCompania,
                pagina,
                tamanoPagina,
                cancellationToken);

            // El método de extensión recibe solo la respuesta del repositorio y construye todo automáticamente
            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de validación en listado de perfiles: {Mensaje}", mensaje);
            }
            return this.BadRequest(MensajeErrorValidacion, mensaje);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al listar perfiles: {Mensaje}", mensaje);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al listar los perfiles del sistema");
        }
    }

    /// <summary>
    /// Busca perfiles del sistema con filtros avanzados (nombre y estado activo) y paginación opcional.
    /// Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía</param>
    /// <param name="nombre">Filtro opcional por nombre de perfil (búsqueda parcial, case-insensitive)</param>
    /// <param name="esActivo">Filtro opcional por estado activo (true = activos, false = inactivos, null = todos)</param>
    /// <param name="pagina">Número de página (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de perfiles paginada o sin paginación según corresponda</returns>
    /// <response code="200">Lista de perfiles obtenida exitosamente</response>
    /// <response code="400">Error de validación en los parámetros de paginación</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("perfiles/buscar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<PerfilItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<PerfilItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> BuscarPerfiles(
        [FromQuery] Guid? idCompania = null,
        [FromQuery] string? nombre = null,
        [FromQuery] bool? esActivo = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Un solo método que determina automáticamente si debe paginar o no
            var respuestaRepositorio = await _buscarPerfilesCasoDeUso.EjecutarAsync(
                idCompania,
                nombre,
                esActivo,
                pagina,
                tamanoPagina,
                cancellationToken);

            // El método de extensión recibe solo la respuesta del repositorio y construye todo automáticamente
            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de validación en búsqueda de perfiles: {Mensaje}", mensaje);
            }
            return this.BadRequest(MensajeErrorValidacion, mensaje);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al buscar perfiles: {Mensaje}", mensaje);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al buscar los perfiles del sistema");
        }
    }

    /// <summary>
    /// Obtiene un perfil por su ID incluyendo todos sus componentes UI relacionados.
    /// Los datos de los componentes se obtienen vía gRPC desde el servicio de Menú.
    /// </summary>
    /// <param name="idPerfil">ID del perfil a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil completo con sus componentes UI relacionados</returns>
    /// <response code="200">Perfil obtenido exitosamente</response>
    /// <response code="404">Perfil no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("perfiles/{idPerfil}")]
    [ProducesResponseType(typeof(RespuestaApi<PerfilDetalleCompletoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPerfilPorId(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerPerfilPorIdCasoDeUso.EjecutarAsync(idPerfil, cancellationToken);

            return this.Ok(resultado, "Perfil obtenido exitosamente");
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            var mensajeEx = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Perfil no encontrado: {IdPerfil}", idPerfil);
            }
            return this.NotFound("Perfil no encontrado", new List<string> { mensajeEx });
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfil por ID: {Mensaje}", mensaje);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el perfil");
        }
    }

    /// <summary>
    /// Crea un nuevo perfil con sus componentes UI relacionados.
    /// Si IdCompania no se proporciona en la solicitud, se tomará del token JWT.
    /// </summary>
    /// <param name="solicitud">Datos del perfil a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil creado con información básica</returns>
    /// <response code="201">Perfil creado exitosamente</response>
    /// <response code="400">Error de validación (código duplicado, componentes inválidos, IdCompania faltante)</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("perfiles")]
    [ProducesResponseType(typeof(RespuestaApi<PerfilCreadoDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearPerfil(
        [FromBody] CrearPerfilSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener usuario y compañía desde token JWT
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";
            var idCompaniaDelToken = User.ObtenerIdCompania();
            
            var resultado = await _crearPerfilCasoDeUso.EjecutarAsync(
                solicitud,
                idCompaniaDelToken,
                usuarioAuditoria,
                cancellationToken);
            
            var respuesta = new RespuestaApi<PerfilCreadoDto>(resultado, 201, "Perfil creado exitosamente");
            return CreatedAtAction(
                nameof(ObtenerPerfilPorId),
                new { idPerfil = resultado.IdPerfil },
                respuesta);
        }
        catch (EntidadYaExisteExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Intento de crear perfil duplicado: {Mensaje}", ex.Message);
            }
            return this.BadRequest("El perfil ya existe", ex.Message);
        }
        catch (ValidacionDominioExcepcion ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de validación al crear perfil: {Mensaje}", mensaje);
            }
            return this.BadRequest("Error de validación", mensaje);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear perfil: {Mensaje}", mensaje);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al crear el perfil");
        }
    }

    /// <summary>
    /// Actualiza un perfil existente con sus componentes UI relacionados.
    /// El IdCompania siempre se toma del token JWT.
    /// Los componentes que no vengan en la solicitud serán desactivados.
    /// </summary>
    /// <param name="idPerfil">ID del perfil a actualizar</param>
    /// <param name="solicitud">Datos del perfil a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil actualizado con estadísticas de cambios</returns>
    /// <response code="200">Perfil actualizado exitosamente</response>
    /// <response code="400">Error de validación (componentes inválidos, IdPerfil no coincide)</response>
    /// <response code="404">Perfil no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPut("perfiles/{idPerfil}")]
    [ProducesResponseType(typeof(RespuestaApi<PerfilActualizadoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarPerfil(
        Guid idPerfil,
        [FromBody] ActualizarPerfilSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar que el IdPerfil de la ruta coincida con el del body
            if (idPerfil != solicitud.IdPerfil)
            {
                var idPerfilBody = solicitud.IdPerfil;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        "IdPerfil de la ruta ({IdPerfilRuta}) no coincide con el del cuerpo ({IdPerfilBody})",
                        idPerfil,
                        idPerfilBody);
                }
                return this.BadRequest(
                    "El IdPerfil de la ruta no coincide con el del cuerpo",
                    $"Ruta: {idPerfil}, Cuerpo: {solicitud.IdPerfil}");
            }

            // Obtener IdCompania del token (siempre requerido)
            var idCompaniaDelToken = User.ObtenerIdCompania();
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _actualizarPerfilCasoDeUso.EjecutarAsync(
                solicitud,
                idCompaniaDelToken,
                usuarioAuditoria,
                cancellationToken);


            return this.Ok(resultado, "Perfil actualizado exitosamente");
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            var idPerfilSolicitud = solicitud.IdPerfil;
            var mensajeEx = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Perfil no encontrado: {IdPerfil}", idPerfilSolicitud);
            }
            return this.NotFound("Perfil no encontrado", new List<string> { mensajeEx });
        }
        catch (EntidadYaExisteExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Intento de actualizar perfil con datos duplicados: {Mensaje}", ex.Message);
            }
            return this.BadRequest("El perfil ya existe", ex.Message);
        }
        catch (ValidacionDominioExcepcion ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de validación al actualizar perfil: {Mensaje}", mensaje);
            }
            return this.BadRequest(MensajeErrorValidacion, mensaje);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar perfil: {Mensaje}", mensaje);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar el perfil");
        }
    }

    /// <summary>
    /// Cambia el estado de un perfil existente (activar o inactivar).
    /// El perfil se marca como activo o inactivo según el valor proporcionado.
    /// No se elimina físicamente de la base de datos.
    /// </summary>
    /// <param name="idPerfil">ID del perfil a cambiar de estado</param>
    /// <param name="solicitud">Solicitud con el estado deseado (activo: true para activar, false para inactivar)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil con su nuevo estado</returns>
    /// <response code="200">Estado del perfil cambiado exitosamente</response>
    /// <response code="400">Error de validación en la solicitud</response>
    /// <response code="404">Perfil no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPut("perfiles/{idPerfil}/estado")]
    [ProducesResponseType(typeof(RespuestaApi<PerfilEstadoCambiadoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CambiarEstadoPerfil(
        Guid idPerfil,
        [FromBody] CambiarEstadoPerfilSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener usuario desde token JWT
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _cambiarEstadoPerfilCasoDeUso.EjecutarAsync(
                idPerfil,
                solicitud.Activo,
                usuarioAuditoria,
                cancellationToken);

            var mensaje = resultado.Activo 
                ? "Perfil activado exitosamente" 
                : "Perfil inactivado exitosamente";

            return this.Ok(resultado, mensaje);
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            var mensajeEx = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Perfil no encontrado para cambiar estado: {IdPerfil}", idPerfil);
            }
            return this.NotFound("Perfil no encontrado", new List<string> { mensajeEx });
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al cambiar estado del perfil: {Mensaje}", mensaje);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al cambiar el estado del perfil");
        }
    }
}

