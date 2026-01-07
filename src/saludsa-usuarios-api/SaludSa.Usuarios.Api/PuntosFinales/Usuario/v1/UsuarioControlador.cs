using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

/// <summary>
/// Controlador para gestión de usuarios según el prompt
/// </summary>
[ApiController]
[Route("api/usuarios/v1")]
[Produces("application/json")]
[Authorize]
public class UsuarioControlador : ControllerBase
{
    private readonly ListarUsuariosCasoDeUso _listarUsuariosCasoDeUso;
    private readonly CrearUsuarioCasoDeUso _crearUsuarioCasoDeUso;
    private readonly ActualizarUsuarioCasoDeUso _actualizarUsuarioCasoDeUso;
    private readonly CambiarEstadoUsuarioCasoDeUso _cambiarEstadoUsuarioCasoDeUso;
    private readonly ObtenerUsuarioCasoDeUso _obtenerUsuarioCasoDeUso;
    private readonly ObtenerPlantillaUsuarioCasoDeUso _obtenerPlantillaUsuarioCasoDeUso;
    private readonly ExportarUsuariosCasoDeUso _exportarUsuariosCasoDeUso;
    private readonly ExcelExportService _excelExportService;
    private readonly ILogger<UsuarioControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;

    public UsuarioControlador(
        ListarUsuariosCasoDeUso listarUsuariosCasoDeUso,
        CrearUsuarioCasoDeUso crearUsuarioCasoDeUso,
        ActualizarUsuarioCasoDeUso actualizarUsuarioCasoDeUso,
        CambiarEstadoUsuarioCasoDeUso cambiarEstadoUsuarioCasoDeUso,
        ObtenerUsuarioCasoDeUso obtenerUsuarioCasoDeUso,
        ObtenerPlantillaUsuarioCasoDeUso obtenerPlantillaUsuarioCasoDeUso,
        ExportarUsuariosCasoDeUso exportarUsuariosCasoDeUso,
        ExcelExportService excelExportService,
        ILogger<UsuarioControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
    {
        _listarUsuariosCasoDeUso = listarUsuariosCasoDeUso;
        _crearUsuarioCasoDeUso = crearUsuarioCasoDeUso;
        _actualizarUsuarioCasoDeUso = actualizarUsuarioCasoDeUso;
        _cambiarEstadoUsuarioCasoDeUso = cambiarEstadoUsuarioCasoDeUso;
        _obtenerUsuarioCasoDeUso = obtenerUsuarioCasoDeUso;
        _obtenerPlantillaUsuarioCasoDeUso = obtenerPlantillaUsuarioCasoDeUso;
        _exportarUsuariosCasoDeUso = exportarUsuariosCasoDeUso;
        _excelExportService = excelExportService;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
    }

    /// <summary>
    /// Lista usuarios con paginación y filtros
    /// </summary>
    /// <param name="page">Número de página</param>
    /// <param name="pageSize">Tamaño de página</param>
    /// <param name="perfil">Filtro por perfil</param>
    /// <param name="estado">Filtro por estado (ACTIVO/INACTIVO)</param>
    /// <param name="identificacion">Filtro por identificación (opcional)</param>
    /// <param name="correo">Filtro por correo (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista paginada de usuarios</returns>
    /// <response code="200">Lista de usuarios obtenida exitosamente</response>
    /// <response code="400">Error de validación en los parámetros</response>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<UsuariosPaginadosRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? perfil = null,
        [FromQuery] string? estado = null,
        [FromQuery] string? identificacion = null,
        [FromQuery] string? correo = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (page < 1)
            {
                return this.BadRequest("El número de página debe ser mayor a 0", "Parámetro 'page' inválido");
            }

            if (pageSize < 1 || pageSize > 100)
            {
                return this.BadRequest("El tamaño de página debe estar entre 1 y 100", "Parámetro 'pageSize' inválido");
            }

            var solicitud = new ListarUsuariosSolicitud(
                Page: page,
                PageSize: pageSize,
                Perfil: perfil,
                Estado: estado,
                Identificacion: identificacion,
                Correo: correo
            );

            var resultado = await _listarUsuariosCasoDeUso.EjecutarAsync(solicitud, cancellationToken);

            return this.Ok(resultado, "Usuarios obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al listar usuarios");
            }
            return this.ErrorDesdeExcepcion(ex, "Error al obtener la lista de usuarios");
        }
    }

    /// <summary>
    /// Obtiene la plantilla Excel para carga masiva de usuarios
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con la plantilla de carga masiva</returns>
    /// <response code="200">Plantilla Excel generada exitosamente</response>
    /// <response code="400">Error si no se encuentra IdCompania en el token</response>
    /// <response code="500">Error al generar la plantilla</response>
    [HttpGet("masivos/plantilla")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPlantilla(CancellationToken cancellationToken)
    {
        try
        {
            // Obtener IdCompania del token
            var idCompania = User.ObtenerIdCompania();
            
            if (!idCompania.HasValue)
            {
                _logger.LogWarning("No se encontró IdCompania en el token del usuario");
                return this.BadRequest("IdCompania requerido", "No se encontró información de compañía en el token");
            }

            _logger.LogInformation("Solicitando plantilla Excel para carga masiva de usuarios. IdCompania: {IdCompania}", idCompania.Value);

            _loggerEventGrid.Info("Solicitud de descarga de plantilla Excel", new Dictionary<string, string>
            {
                { "Accion", "DescargarPlantillaExcel" },
                { "Tipo", "CargaMasivaUsuarios" },
                { "IdCompania", idCompania.Value.ToString() }
            });

            var excelBytes = await _obtenerPlantillaUsuarioCasoDeUso.EjecutarAsync(idCompania.Value, cancellationToken);

            const string nombreArchivo = "plantilla usuarios.xlsx";
            const string tipoContenido = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

            _loggerEventGrid.Info("Plantilla Excel generada exitosamente", new Dictionary<string, string>
            {
                { "TamañoBytes", excelBytes.Length.ToString() },
                { "NombreArchivo", nombreArchivo }
            });

            return File(excelBytes, tipoContenido, nombreArchivo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar la plantilla Excel");
            _loggerEventGrid.Error("Error al generar plantilla Excel", ex, new Dictionary<string, string>
            {
                { "Accion", "DescargarPlantillaExcel" }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al generar la plantilla Excel");
        }
    }

    /// <summary>
    /// Obtiene un usuario por su ID
    /// </summary>
    /// <param name="id">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Datos completos del usuario</returns>
    /// <response code="200">Usuario obtenido exitosamente</response>
    /// <response code="404">Usuario no encontrado</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(RespuestaApi<UsuarioRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var resultado = await _obtenerUsuarioCasoDeUso.EjecutarAsync(id, cancellationToken);

            return this.Ok(resultado, "Usuario obtenido exitosamente");
        }
        catch (UsuarioNoEncontradoExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Usuario no encontrado: {IdUsuario}", id);
            }
            return this.NotFound("Usuario no encontrado", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener usuario por ID");
            }
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el usuario");
        }
    }

    /// <summary>
    /// Crea un nuevo usuario
    /// </summary>
    /// <param name="dto">Datos del usuario a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Usuario creado</returns>
    /// <response code="201">Usuario creado exitosamente</response>
    /// <response code="400">Error de validación</response>
    /// <response code="409">El usuario ya existe (correo o identificación duplicados)</response>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<UsuarioRespuesta>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(
        [FromBody] CrearUsuarioSolicitud dto,
        CancellationToken cancellationToken)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Creando nuevo usuario");
            }
            
            // Obtener IdCompania del token si no viene en el request
            var idCompaniaDelToken = User.ObtenerIdCompania();
            var idCompaniaFinal = dto.IdCompania ?? idCompaniaDelToken;

            if (!idCompaniaFinal.HasValue)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("No se encontró IdCompania ni en el request ni en el token");
                }
                return this.BadRequest("IdCompania requerido", "No se encontró información de compañía en el token y no se proporcionó en el request");
            }

            // Crear DTO con IdCompania
            var dtoConCompania = dto with { IdCompania = idCompaniaFinal.Value };
            
            _loggerEventGrid.Info("Solicitud de creación de usuario", new Dictionary<string, string>
            {
                { "Accion", "CrearUsuario" },
                { "Correo", dto.Correo },
                { "IdCompania", idCompaniaFinal.Value.ToString() }
            });

            var resultado = await _crearUsuarioCasoDeUso.EjecutarAsync(dtoConCompania, cancellationToken);
            
            _loggerEventGrid.Info("Usuario creado exitosamente", new Dictionary<string, string>
            {
                { "UsuarioId", resultado.IdUsuario.ToString() }
            });

            return this.Created(resultado, "Usuario creado exitosamente");
        }
        catch (ValidacionDominioExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de validación al crear usuario");
            }
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadYaExisteExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Usuario ya existe");
            }
            var respuesta = RespuestaApi.Error(409, "El usuario ya existe", new List<string> { ex.Message });
            return new ObjectResult(respuesta) { StatusCode = 409 };
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Entidad no encontrada al crear usuario");
            }
            return this.BadRequest("Entidad no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear usuario");
            }
            return this.ErrorDesdeExcepcion(ex, "Error al crear el usuario");
        }
    }

    /// <summary>
    /// Actualiza un usuario existente
    /// </summary>
    /// <param name="id">ID del usuario a actualizar</param>
    /// <param name="dto">Datos del usuario a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Usuario actualizado</returns>
    /// <response code="200">Usuario actualizado exitosamente</response>
    /// <response code="400">Error de validación</response>
    /// <response code="404">Usuario no encontrado</response>
    /// <response code="409">Conflicto (correo o identificación duplicados)</response>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(RespuestaApi<UsuarioRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Actualizar(
        [FromRoute] Guid id,
        [FromBody] ActualizarUsuarioSolicitud dto,
        CancellationToken cancellationToken)
    {
        try
        {
            if (id != dto.IdUsuario)
            {
                return this.BadRequest("El ID de la ruta no coincide con el ID del cuerpo", "ID inválido");
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Actualizando usuario con ID: {IdUsuario}", id);
            }

            var resultado = await _actualizarUsuarioCasoDeUso.EjecutarAsync(dto, cancellationToken);

            return this.Ok(resultado, "Usuario actualizado exitosamente");
        }
        catch (UsuarioNoEncontradoExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Usuario no encontrado: {IdUsuario}", id);
            }
            return this.NotFound("Usuario no encontrado", new List<string> { ex.Message });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de validación al actualizar usuario");
            }
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadYaExisteExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Conflicto al actualizar usuario");
            }
            var respuesta = RespuestaApi.Error(409, "Conflicto de datos", new List<string> { ex.Message });
            return new ObjectResult(respuesta) { StatusCode = 409 };
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Entidad no encontrada al actualizar usuario");
            }
            return this.BadRequest("Entidad no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar usuario");
            }
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar el usuario");
        }
    }

    /// <summary>
    /// Cambia el estado de un usuario (activar/inactivar)
    /// </summary>
    /// <param name="id">ID del usuario</param>
    /// <param name="solicitud">Solicitud con el estado deseado</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Confirmación de cambio de estado</returns>
    /// <response code="200">Estado del usuario cambiado exitosamente</response>
    /// <response code="400">Error de validación</response>
    /// <response code="404">Usuario no encontrado</response>
    [HttpPatch("{id}/estado")]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        [FromRoute] Guid id,
        [FromBody] CambiarEstadoUsuarioSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        try
        {
            if (id != solicitud.IdUsuario)
            {
                return this.BadRequest("El ID de la ruta no coincide con el ID del cuerpo", "ID inválido");
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var estado = solicitud.Activo ? "Activo" : "Inactivo";
                _logger.LogInformation("Cambiando estado del usuario con ID: {IdUsuario} a {Estado}", id, estado);
            }

            await _cambiarEstadoUsuarioCasoDeUso.EjecutarAsync(id, solicitud.Activo, cancellationToken);

            var mensaje = solicitud.Activo ? "Usuario activado exitosamente" : "Usuario inactivado exitosamente";
            var respuesta = RespuestaApi.Exito(mensaje);
            return new OkObjectResult(respuesta);
        }
        catch (UsuarioNoEncontradoExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Usuario no encontrado: {IdUsuario}", id);
            }
            return this.NotFound("Usuario no encontrado", new List<string> { ex.Message });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de validación al cambiar estado del usuario");
            }
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al cambiar estado del usuario");
            }
            return this.ErrorDesdeExcepcion(ex, "Error al cambiar el estado del usuario");
        }
    }

    /// <summary>
    /// Exporta usuarios a Excel con los mismos filtros que el método Listar
    /// </summary>
    /// <param name="perfil">Filtro por perfil</param>
    /// <param name="estado">Filtro por estado (ACTIVO/INACTIVO)</param>
    /// <param name="identificacion">Filtro por identificación (opcional)</param>
    /// <param name="correo">Filtro por correo (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con los usuarios</returns>
    /// <response code="200">Archivo Excel generado exitosamente</response>
    /// <response code="400">Error de validación en los parámetros</response>
    [HttpGet("exportar")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Exportar(
        [FromQuery] string? perfil = null,
        [FromQuery] string? estado = null,
        [FromQuery] string? identificacion = null,
        [FromQuery] string? correo = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Iniciando exportación de usuarios a Excel");
            }

            // Obtener todos los usuarios con filtros
            var usuarios = await _exportarUsuariosCasoDeUso.EjecutarAsync(
                perfil,
                estado,
                identificacion,
                correo,
                cancellationToken);

            if (usuarios.Count == 0)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("No se encontraron usuarios para exportar");
                }
                return this.BadRequest("No se encontraron usuarios para exportar", "No hay datos");
            }

            // Generar archivo Excel
            var excelBytes = _excelExportService.ExportarUsuarios(usuarios);

            // Generar nombre de archivo con fecha y hora
            var nombreArchivo = $"Usuarios_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Exportación completada: {Count} usuarios exportados", usuarios.Count);
            }

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al exportar usuarios a Excel");
            }
            return this.ErrorDesdeExcepcion(ex, "Error al exportar usuarios a Excel");
        }
    }
}
