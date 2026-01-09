using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    private readonly ObtenerUsuariosPorJerarquiaCasoDeUso _obtenerUsuariosPorJerarquiaCasoDeUso;
    private readonly ExcelExportService _excelExportService;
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
        ObtenerUsuariosPorJerarquiaCasoDeUso obtenerUsuariosPorJerarquiaCasoDeUso,
        ExcelExportService excelExportService,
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
        _obtenerUsuariosPorJerarquiaCasoDeUso = obtenerUsuariosPorJerarquiaCasoDeUso;
        _excelExportService = excelExportService;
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
            _loggerEventGrid.Error("Error al listar usuarios", ex, new Dictionary<string, string>
            {
                { "Accion", "ListarUsuarios" }
            });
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
                _loggerEventGrid.Info("No se encontró IdCompania en el token del usuario", new Dictionary<string, string>
                {
                    { "Accion", "ObtenerPlantilla" },
                    { "Error", "IdCompaniaNoEncontrado" }
                });
                return this.BadRequest("IdCompania requerido", "No se encontró información de compañía en el token");
            }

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
            _loggerEventGrid.Error("Error al generar la plantilla Excel", ex, new Dictionary<string, string>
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
            _loggerEventGrid.Info("Usuario no encontrado", new Dictionary<string, string>
            {
                { "Accion", "ObtenerUsuarioPorId" },
                { "IdUsuario", id.ToString() },
                { "Error", "UsuarioNoEncontrado" }
            });
            return this.NotFound("Usuario no encontrado", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuario por ID", ex, new Dictionary<string, string>
            {
                { "Accion", "ObtenerUsuarioPorId" },
                { "IdUsuario", id.ToString() }
            });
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
            // Obtener IdCompania del token si no viene en el request
            var idCompaniaDelToken = User.ObtenerIdCompania();
            var idCompaniaFinal = dto.IdCompania ?? idCompaniaDelToken;

            if (!idCompaniaFinal.HasValue)
            {
                _loggerEventGrid.Info("No se encontró IdCompania ni en el request ni en el token", new Dictionary<string, string>
                {
                    { "Accion", "CrearUsuario" },
                    { "Error", "IdCompaniaNoEncontrado" }
                });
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
            _loggerEventGrid.Info("Error de validación al crear usuario", new Dictionary<string, string>
            {
                { "Accion", "CrearUsuario" },
                { "Error", "ValidacionDominio" },
                { "Mensaje", ex.Message }
            });
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadYaExisteExcepcion ex)
        {
            _loggerEventGrid.Info("Usuario ya existe", new Dictionary<string, string>
            {
                { "Accion", "CrearUsuario" },
                { "Error", "UsuarioYaExiste" },
                { "Mensaje", ex.Message }
            });
            var respuesta = RespuestaApi.Error(409, "El usuario ya existe", new List<string> { ex.Message });
            return new ObjectResult(respuesta) { StatusCode = 409 };
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            _loggerEventGrid.Info("Entidad no encontrada al crear usuario", new Dictionary<string, string>
            {
                { "Accion", "CrearUsuario" },
                { "Error", "EntidadNoEncontrada" },
                { "Mensaje", ex.Message }
            });
            return this.BadRequest("Entidad no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear usuario", ex, new Dictionary<string, string>
            {
                { "Accion", "CrearUsuario" }
            });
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

            var resultado = await _actualizarUsuarioCasoDeUso.EjecutarAsync(dto, cancellationToken);

            return this.Ok(resultado, "Usuario actualizado exitosamente");
        }
        catch (UsuarioNoEncontradoExcepcion ex)
        {
            _loggerEventGrid.Info("Usuario no encontrado", new Dictionary<string, string>
            {
                { "Accion", "ActualizarUsuario" },
                { "IdUsuario", id.ToString() },
                { "Error", "UsuarioNoEncontrado" }
            });
            return this.NotFound("Usuario no encontrado", new List<string> { ex.Message });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            _loggerEventGrid.Info("Error de validación al actualizar usuario", new Dictionary<string, string>
            {
                { "Accion", "ActualizarUsuario" },
                { "IdUsuario", id.ToString() },
                { "Error", "ValidacionDominio" },
                { "Mensaje", ex.Message }
            });
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadYaExisteExcepcion ex)
        {
            _loggerEventGrid.Info("Conflicto al actualizar usuario", new Dictionary<string, string>
            {
                { "Accion", "ActualizarUsuario" },
                { "IdUsuario", id.ToString() },
                { "Error", "Conflicto" },
                { "Mensaje", ex.Message }
            });
            var respuesta = RespuestaApi.Error(409, "Conflicto de datos", new List<string> { ex.Message });
            return new ObjectResult(respuesta) { StatusCode = 409 };
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            _loggerEventGrid.Info("Entidad no encontrada al actualizar usuario", new Dictionary<string, string>
            {
                { "Accion", "ActualizarUsuario" },
                { "IdUsuario", id.ToString() },
                { "Error", "EntidadNoEncontrada" },
                { "Mensaje", ex.Message }
            });
            return this.BadRequest("Entidad no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar usuario", ex, new Dictionary<string, string>
            {
                { "Accion", "ActualizarUsuario" },
                { "IdUsuario", id.ToString() }
            });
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

            await _cambiarEstadoUsuarioCasoDeUso.EjecutarAsync(id, solicitud.Activo, cancellationToken);

            var mensaje = solicitud.Activo ? "Usuario activado exitosamente" : "Usuario inactivado exitosamente";
            var respuesta = RespuestaApi.Exito(mensaje);
            return new OkObjectResult(respuesta);
        }
        catch (UsuarioNoEncontradoExcepcion ex)
        {
            _loggerEventGrid.Info("Usuario no encontrado", new Dictionary<string, string>
            {
                { "Accion", "CambiarEstadoUsuario" },
                { "IdUsuario", id.ToString() },
                { "Error", "UsuarioNoEncontrado" }
            });
            return this.NotFound("Usuario no encontrado", new List<string> { ex.Message });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            _loggerEventGrid.Info("Error de validación al cambiar estado del usuario", new Dictionary<string, string>
            {
                { "Accion", "CambiarEstadoUsuario" },
                { "IdUsuario", id.ToString() },
                { "Error", "ValidacionDominio" },
                { "Mensaje", ex.Message }
            });
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al cambiar estado del usuario", ex, new Dictionary<string, string>
            {
                { "Accion", "CambiarEstadoUsuario" },
                { "IdUsuario", id.ToString() }
            });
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
            // Obtener todos los usuarios con filtros
            var usuarios = await _exportarUsuariosCasoDeUso.EjecutarAsync(
                perfil,
                estado,
                identificacion,
                correo,
                cancellationToken);

            if (usuarios.Count == 0)
            {
                _loggerEventGrid.Info("No se encontraron usuarios para exportar", new Dictionary<string, string>
                {
                    { "Accion", "ExportarUsuarios" },
                    { "Error", "NoHayDatos" }
                });
                return this.BadRequest("No se encontraron usuarios para exportar", "No hay datos");
            }

            // Generar archivo Excel
            var excelBytes = _excelExportService.ExportarUsuarios(usuarios);

            // Generar nombre de archivo con fecha y hora
            var nombreArchivo = $"Usuarios_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            _loggerEventGrid.Info("Exportación completada", new Dictionary<string, string>
            {
                { "Accion", "ExportarUsuarios" },
                { "CantidadUsuarios", usuarios.Count.ToString() }
            });

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar usuarios a Excel", ex, new Dictionary<string, string>
            {
                { "Accion", "ExportarUsuarios" }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar usuarios a Excel");
        }
    }

    /// <summary>
    /// Obtiene usuarios por jerarquía según el IdAffinity del lugar especificado
    /// Solo retorna usuarios si el usuario autenticado tiene jerarquía superior
    /// </summary>
    /// <param name="idCompania">ID de la compañía (opcional, si no viene se toma del token)</param>
    /// <param name="idAffinity">IdAffinity del lugar para obtener su jerarquía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios con idUsuario, idAffinity, nombres y apellidos</returns>
    /// <response code="200">Usuarios obtenidos exitosamente</response>
    /// <response code="400">Error de validación en los parámetros</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    [HttpGet("por-jerarquia")]
    [ProducesResponseType(typeof(RespuestaApi<List<UsuarioJerarquiaRespuesta>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ObtenerPorJerarquia(
        [FromQuery] Guid? idCompania = null,
        [FromQuery] int? idAffinity = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Log de parámetros recibidos en el controlador
            _loggerEventGrid.Info("=== CONTROLADOR: Parámetros recibidos ===", new Dictionary<string, string>
            {
                { "Accion", "ObtenerUsuariosPorJerarquia" },
                { "IdCompania_QueryParam", idCompania?.ToString() ?? "NULL" },
                { "IdAffinity_QueryParam", idAffinity?.ToString() ?? "NULL" },
                { "IdAffinity_HasValue", idAffinity.HasValue.ToString() }
            });

            // Obtener usuario autenticado del token
            var idUsuarioAutenticado = User.ObtenerIdUsuario();

            // Crear solicitud
            var solicitud = new ObtenerUsuariosPorJerarquiaSolicitud(
                IdCompania: idCompania,
                IdAffinity: idAffinity
            );

            _loggerEventGrid.Info("Solicitud de usuarios por jerarquía", new Dictionary<string, string>
            {
                { "Accion", "ObtenerUsuariosPorJerarquia" },
                { "IdUsuarioAutenticado", idUsuarioAutenticado.ToString() },
                { "IdCompania", idCompania?.ToString() ?? "DelToken" },
                { "IdAffinity", idAffinity?.ToString() ?? "No proporcionado" },
                { "IdAffinity_HasValue", idAffinity.HasValue.ToString() }
            });

            var resultado = await _obtenerUsuariosPorJerarquiaCasoDeUso.EjecutarAsync(
                idUsuarioAutenticado,
                solicitud,
                cancellationToken);

            _loggerEventGrid.Info("Usuarios obtenidos por jerarquía exitosamente", new Dictionary<string, string>
            {
                { "CantidadUsuarios", resultado.Count.ToString() }
            });

            return this.Ok(resultado, "Usuarios obtenidos exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Info("Error de autenticación al obtener usuarios por jerarquía", new Dictionary<string, string>
            {
                { "Accion", "ObtenerUsuariosPorJerarquia" },
                { "Error", "UnauthorizedAccess" },
                { "Mensaje", ex.Message }
            });
            var respuesta = RespuestaApi.Error(401, "Token inválido o no proporcionado", new List<string> { ex.Message });
            return new ObjectResult(respuesta) { StatusCode = 401 };
        }
        catch (InvalidOperationException ex)
        {
            _loggerEventGrid.Info("Error de operación al obtener usuarios por jerarquía", new Dictionary<string, string>
            {
                { "Accion", "ObtenerUsuariosPorJerarquia" },
                { "Error", "InvalidOperation" },
                { "Mensaje", ex.Message }
            });
            return this.BadRequest("Error de operación", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuarios por jerarquía", ex, new Dictionary<string, string>
            {
                { "Accion", "ObtenerUsuariosPorJerarquia" }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener usuarios por jerarquía");
        }
    }
}
