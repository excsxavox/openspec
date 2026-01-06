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
    private readonly ObtenerPerfilPorIdCasoDeUso _obtenerPerfilPorIdCasoDeUso;
    private readonly CrearPerfilCasoDeUso _crearPerfilCasoDeUso;
    private readonly ActualizarPerfilCasoDeUso _actualizarPerfilCasoDeUso;
    private readonly CambiarEstadoPerfilCasoDeUso _cambiarEstadoPerfilCasoDeUso;
    private readonly ILogger<PerfilControlador> _logger;

    public PerfilControlador(
        ObtenerMenuUsuarioCasoDeUso obtenerMenuCasoDeUso,
        ListarPerfilesCasoDeUso listarPerfilesCasoDeUso,
        ObtenerPerfilPorIdCasoDeUso obtenerPerfilPorIdCasoDeUso,
        CrearPerfilCasoDeUso crearPerfilCasoDeUso,
        ActualizarPerfilCasoDeUso actualizarPerfilCasoDeUso,
        CambiarEstadoPerfilCasoDeUso cambiarEstadoPerfilCasoDeUso,
        ILogger<PerfilControlador> logger)
    {
        _obtenerMenuCasoDeUso = obtenerMenuCasoDeUso;
        _listarPerfilesCasoDeUso = listarPerfilesCasoDeUso;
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
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Usuario {IdUsuario} solicitando su menú", idUsuario);
            }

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
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Listando perfiles del sistema - IdCompania: {IdCompania}, Pagina: {Pagina}, Tamaño: {TamanoPagina}",
                    idCompania, pagina, tamanoPagina);
            }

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
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                var mensaje = ex.Message;
                _logger.LogWarning(ex, "Error de validación en listado de perfiles: {Mensaje}", mensaje);
            }
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                var mensaje = ex.Message;
                _logger.LogError(ex, "Error al listar perfiles: {Mensaje}", mensaje);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al listar los perfiles del sistema");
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
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Obteniendo perfil por ID: {IdPerfil}", idPerfil);
            }

            var resultado = await _obtenerPerfilPorIdCasoDeUso.EjecutarAsync(idPerfil, cancellationToken);

            return this.Ok(resultado, "Perfil obtenido exitosamente");
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Perfil no encontrado: {IdPerfil}", idPerfil);
            }
            return this.NotFound("Perfil no encontrado", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                var mensaje = ex.Message;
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
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var codigoPerfil = solicitud.CodigoPerfil;
                var count = solicitud.ComponentesUI.Count;
                var idCompania = solicitud.IdCompania;
                _logger.LogInformation(
                    "Creando perfil: {CodigoPerfil} con {Count} componentes. Usuario: {Usuario}, IdCompania solicitado: {IdCompania}, IdCompania del token: {IdCompaniaToken}",
                    codigoPerfil,
                    count,
                    usuarioAuditoria,
                    idCompania,
                    idCompaniaDelToken);
            }
            
            var resultado = await _crearPerfilCasoDeUso.EjecutarAsync(
                solicitud,
                idCompaniaDelToken,
                usuarioAuditoria,
                cancellationToken);
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var codigoPerfil = resultado.CodigoPerfil;
                var idPerfil = resultado.IdPerfil;
                _logger.LogInformation(
                    "Perfil creado exitosamente: {CodigoPerfil} con ID {IdPerfil}",
                    codigoPerfil,
                    idPerfil);
            }
            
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
                var codigo = solicitud.CodigoPerfil;
                _logger.LogWarning(ex, "Intento de crear perfil con código duplicado: {Codigo}", codigo);
            }
            return this.BadRequest("El perfil ya existe", ex.Message);
        }
        catch (ValidacionDominioExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                var mensaje = ex.Message;
                _logger.LogWarning(ex, "Error de validación al crear perfil: {Mensaje}", mensaje);
            }
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                var mensaje = ex.Message;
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
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    var idPerfilBody = solicitud.IdPerfil;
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

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idPerfilSolicitud = solicitud.IdPerfil;
                var count = solicitud.ComponentesUI.Count;
                _logger.LogInformation(
                    "Actualizando perfil: {IdPerfil} con {Count} componentes. Usuario: {Usuario}, IdCompania del token: {IdCompaniaToken}",
                    idPerfilSolicitud,
                    count,
                    usuarioAuditoria,
                    idCompaniaDelToken);
            }

            var resultado = await _actualizarPerfilCasoDeUso.EjecutarAsync(
                solicitud,
                idCompaniaDelToken,
                usuarioAuditoria,
                cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var codigoPerfil = resultado.CodigoPerfil;
                var idPerfilResultado = resultado.IdPerfil;
                var creados = resultado.ComponentesCreados;
                var actualizados = resultado.ComponentesActualizados;
                _logger.LogInformation(
                    "Perfil actualizado exitosamente: {CodigoPerfil} con ID {IdPerfil}. Creados: {Creados}, Actualizados: {Actualizados}",
                    codigoPerfil,
                    idPerfilResultado,
                    creados,
                    actualizados);
            }

            return this.Ok(resultado, "Perfil actualizado exitosamente");
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                var idPerfilSolicitud = solicitud.IdPerfil;
                _logger.LogWarning(ex, "Perfil no encontrado: {IdPerfil}", idPerfilSolicitud);
            }
            return this.NotFound("Perfil no encontrado", new List<string> { ex.Message });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                var mensaje = ex.Message;
                _logger.LogWarning(ex, "Error de validación al actualizar perfil: {Mensaje}", mensaje);
            }
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                var mensaje = ex.Message;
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
            var accion = solicitud.Activo ? "activar" : "inactivar";

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "{Accion} perfil: {IdPerfil}. Usuario: {Usuario}",
                    accion,
                    idPerfil,
                    usuarioAuditoria);
            }

            var resultado = await _cambiarEstadoPerfilCasoDeUso.EjecutarAsync(
                idPerfil,
                solicitud.Activo,
                usuarioAuditoria,
                cancellationToken);

            var mensaje = resultado.Activo 
                ? "Perfil activado exitosamente" 
                : "Perfil inactivado exitosamente";

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var codigoPerfil = resultado.CodigoPerfil;
                var idPerfilResultado = resultado.IdPerfil;
                _logger.LogInformation(
                    "{Mensaje}: {CodigoPerfil} con ID {IdPerfil}",
                    mensaje,
                    codigoPerfil,
                    idPerfilResultado);
            }

            return this.Ok(resultado, mensaje);
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Perfil no encontrado para cambiar estado: {IdPerfil}", idPerfil);
            }
            return this.NotFound("Perfil no encontrado", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                var mensaje = ex.Message;
                _logger.LogError(ex, "Error al cambiar estado del perfil: {Mensaje}", mensaje);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al cambiar el estado del perfil");
        }
    }
}

