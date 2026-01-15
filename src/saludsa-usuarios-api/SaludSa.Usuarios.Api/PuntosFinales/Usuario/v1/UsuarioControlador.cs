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

    // Constantes para literales repetidos (S1192)
    private const string ClaveIdUsuario = "IdUsuario";
    private const string ClaveMensaje = "Mensaje";
    private const string ClaveAccion = "Accion";
    private const string ClaveIdCompania = "IdCompania";
    private const string ClaveError = "Error";
    private const string AccionListarUsuarios = "ListarUsuarios";
    private const string AccionObtenerPlantilla = "ObtenerPlantilla";
    private const string AccionObtenerPlantillaConCompaniaDiferente = "ObtenerPlantillaConCompaniaDiferente";
    private const string AccionObtenerPlantillaSinTokenCompania = "ObtenerPlantillaSinTokenCompania";
    private const string AccionDescargarPlantillaExcel = "DescargarPlantillaExcel";
    private const string AccionObtenerUsuarioPorId = "ObtenerUsuarioPorId";
    private const string AccionCrearUsuario = "CrearUsuario";
    private const string AccionActualizarUsuario = "ActualizarUsuario";
    private const string AccionCambiarEstadoUsuario = "CambiarEstadoUsuario";
    private const string AccionExportarUsuarios = "ExportarUsuarios";
    private const string AccionObtenerUsuariosPorJerarquia = "ObtenerUsuariosPorJerarquia";
    private const string MensajeUsuarioNoEncontrado = "Usuario no encontrado";
    
    // Constantes para códigos de error repetidos
    private const string ErrorValidacionDominio = "ValidacionDominio";
    private const string ErrorUsuarioNoEncontrado = "UsuarioNoEncontrado";
    private const string ErrorUsuarioYaExiste = "UsuarioYaExiste";
    private const string ErrorEntidadNoEncontrada = "EntidadNoEncontrada";
    private const string ErrorConflicto = "Conflicto";
    private const string ErrorUnauthorizedAccess = "UnauthorizedAccess";
    private const string ErrorInvalidOperation = "InvalidOperation";
    private const string ErrorIdCompaniaInvalido = "IdCompaniaInvalido";
    private const string ErrorUsuarioIdNoEncontrado = "UsuarioIdNoEncontrado";
    private const string ErrorIdCompaniaNoEncontrado = "IdCompaniaNoEncontrado";
    private const string ErrorNoHayDatos = "NoHayDatos";
    
    // Constantes para claves de logging repetidas
    private const string ClaveIdUsuarioAutenticado = "IdUsuarioAutenticado";
    private const string ClaveIdAffinity = "IdAffinity";
    private const string ClaveIdAffinityHasValue = "IdAffinity_HasValue";
    private const string ClaveCantidadUsuarios = "CantidadUsuarios";
    private const string ClaveIdCompaniaQueryParam = "IdCompania_QueryParam";
    private const string ClaveIdAffinityQueryParam = "IdAffinity_QueryParam";
    private const string ValorNull = "NULL";
    private const string ValorDelToken = "DelToken";
    private const string ValorNoProporcionado = "No proporcionado";

    /// <summary>
    /// Lista usuarios con paginación y filtros opcionales
    /// </summary>
    /// <param name="page">Número de página (mínimo 1)</param>
    /// <param name="pageSize">Tamaño de página (entre 1 y 100)</param>
    /// <param name="idCompania">ID de la compañía (requerido). Filtra usuarios en Usuario API y perfiles en Perfil API (tablas Perfil y PerfilUsuario)</param>
    /// <param name="idPerfiles">Filtro por IDs de perfiles (opcional). Acepta múltiples valores.
    /// Ejemplo: ?idPerfiles=guid1&idPerfiles=guid2 o ?idPerfiles=guid1,guid2</param>
    /// <param name="estado">Filtro por estado: ACTIVO o INACTIVO (opcional)</param>
    /// <param name="identificacion">Filtro por identificación - búsqueda parcial (opcional)</param>
    /// <param name="correo">Filtro por correo - búsqueda parcial (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista paginada de usuarios</returns>
    /// <response code="200">Lista de usuarios obtenida exitosamente</response>
    /// <response code="400">Error de validación en los parámetros</response>
    /// <remarks>
    /// Ejemplos de uso:
    /// 
    /// - Listar todos: GET /usuarios?idCompania=guid&page=1&pageSize=10
    /// - Filtrar por perfil: GET /usuarios?idCompania=guid&idPerfiles=guid1&page=1&pageSize=10
    /// - Múltiples perfiles: GET /usuarios?idCompania=guid&idPerfiles=guid1&idPerfiles=guid2&page=1&pageSize=10
    /// - Todos los filtros: GET /usuarios?idCompania=guid&idPerfiles=guid1&estado=ACTIVO&identificacion=123&page=1&pageSize=10
    /// 
    /// IMPORTANTE: El idCompania es obligatorio y se usa para:
    /// 1. Filtrar usuarios en la tabla Usuarios (Usuario API)
    /// 2. Filtrar perfiles en la tabla Perfil (Perfil API)
    /// 3. Filtrar relaciones usuario-perfil en la tabla PerfilUsuario (Perfil API)
    /// Si se proporciona idPerfiles, solo se retornarán usuarios que tengan AL MENOS UNO de los perfiles especificados en la compañía indicada.
    /// </remarks>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<UsuariosPaginadosRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        [FromQuery] Guid idCompania,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] List<Guid>? idPerfiles = null,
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

            // Validate idCompania (mandatory)
            if (idCompania == Guid.Empty)
            {
                return this.BadRequest(
                    "El IdCompania es requerido y debe ser un GUID válido", 
                    "Parámetro 'idCompania' inválido");
            }

            // Validate idPerfiles (optional but if provided must be valid GUIDs)
            if (idPerfiles != null && idPerfiles.Count > 0)
            {
                if (idPerfiles.Any(id => id == Guid.Empty))
                {
                    return this.BadRequest("Los IDs de perfiles deben ser GUIDs válidos", "Parámetro 'idPerfiles' inválido");
                }
                
                _loggerEventGrid.Info("Listando usuarios con filtro de perfiles", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionListarUsuarios },
                    { ClaveIdCompania, idCompania.ToString() },
                    { "CantidadPerfiles", idPerfiles.Count.ToString() },
                    { "Perfiles", string.Join(", ", idPerfiles) }
                });
            }
            else
            {
                _loggerEventGrid.Info("Listando usuarios por compañía", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionListarUsuarios },
                    { ClaveIdCompania, idCompania.ToString() }
                });
            }

            var solicitud = new ListarUsuariosSolicitud(
                IdCompania: idCompania,
                Page: page,
                PageSize: pageSize,
                IdPerfiles: idPerfiles,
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
                { ClaveAccion, AccionListarUsuarios }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener la lista de usuarios");
        }
    }

    /// <summary>
    /// Obtiene la plantilla Excel para carga masiva de usuarios
    /// </summary>
    /// <param name="idCompania">ID de la compañía para la cual se generará la plantilla (requerido)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con la plantilla de carga masiva</returns>
    /// <response code="200">Plantilla Excel generada exitosamente</response>
    /// <response code="400">Error si el parámetro idCompania no es válido o si no se puede autenticar al usuario</response>
    /// <response code="500">Error al generar la plantilla</response>
    /// <remarks>
    /// Si el idCompania del parámetro difiere del idCompania del token del usuario, se registrará un log de auditoría.
    /// Esto permite identificar cuando un usuario está accediendo a información de una compañía diferente a la de su token.
    /// </remarks>
    [HttpGet("masivos/plantilla/{idCompania}")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPlantilla(
        [FromRoute] Guid idCompania,
        CancellationToken cancellationToken)
    {
        try
        {
            // Validar parámetro idCompania
            if (idCompania == Guid.Empty)
            {
                _loggerEventGrid.Info("IdCompania inválido recibido como parámetro", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerPlantilla },
                    { ClaveError, ErrorIdCompaniaInvalido },
                    { ClaveIdCompania, idCompania.ToString() }
                });
                return this.BadRequest("IdCompania inválido", "El parámetro idCompania es requerido y debe ser un GUID válido");
            }

            // Obtener IdCompania del token para comparación y auditoría
            var idCompaniaToken = User.ObtenerIdCompania();
            
            // Obtener IdUsuario para auditoría - requerido para seguridad
            Guid idUsuario;
            try
            {
                idUsuario = User.ObtenerIdUsuario();
            }
            catch (UnauthorizedAccessException ex)
            {
                _loggerEventGrid.Error("No se pudo obtener el ID de usuario del token", ex, new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerPlantilla },
                    { ClaveError, ErrorUsuarioIdNoEncontrado }
                });
                return this.BadRequest("Usuario no autenticado", "No se pudo obtener información del usuario desde el token de autenticación");
            }

            // Comparar y registrar auditoría si son diferentes
            if (idCompaniaToken.HasValue)
            {
                if (idCompaniaToken.Value != idCompania)
                {
                    // Log de advertencia: el usuario está accediendo a datos de otra compañía
                    _loggerEventGrid.Warning("IdCompania del parámetro difiere del token del usuario", new Dictionary<string, string>
                    {
                        { ClaveAccion, AccionObtenerPlantillaConCompaniaDiferente },
                        { "Advertencia", "CompaniaParametroDiferenteAToken" },
                        { "IdCompaniaToken", idCompaniaToken.Value.ToString() },
                        { "IdCompaniaParametro", idCompania.ToString() },
                        { "IdCompaniaUtilizado", idCompania.ToString() },
                        { "UsuarioId", idUsuario.ToString() },
                        { "Endpoint", "GET /api/usuarios/v1/masivos/plantilla" },
                        { "TipoDiscrepancia", "TokenVsParametro" }
                    });
                }
                else
                {
                    // Log informativo: operación normal, el idCompania coincide
                    _loggerEventGrid.Info("IdCompania del parámetro coincide con el token", new Dictionary<string, string>
                    {
                        { ClaveAccion, AccionObtenerPlantilla },
                        { ClaveIdCompania, idCompania.ToString() },
                        { "Coincidencia", "TokenYParametroIguales" }
                    });
                }
            }
            else
            {
                // Log de advertencia: no hay idCompania en el token
                _loggerEventGrid.Warning("No se encontró IdCompania en el token del usuario, usando parámetro", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerPlantillaSinTokenCompania },
                    { "Advertencia", "TokenSinIdCompania" },
                    { "IdCompaniaParametro", idCompania.ToString() },
                    { "IdCompaniaUtilizado", idCompania.ToString() },
                    { "UsuarioId", idUsuario.ToString() }
                });
            }

            _loggerEventGrid.Info("Solicitud de descarga de plantilla Excel", new Dictionary<string, string>
            {
                { ClaveAccion, AccionDescargarPlantillaExcel },
                { "Tipo", "CargaMasivaUsuarios" },
                { ClaveIdCompania, idCompania.ToString() },
                { "OrigenIdCompania", "Parametro" },
                { "DiscrepanciaConToken", (idCompaniaToken.HasValue && idCompaniaToken.Value != idCompania).ToString() }
            });

            var excelBytes = await _obtenerPlantillaUsuarioCasoDeUso.EjecutarAsync(idCompania, cancellationToken);

            const string nombreArchivo = "plantilla usuarios.xlsx";
            const string tipoContenido = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

            _loggerEventGrid.Info("Plantilla Excel generada exitosamente", new Dictionary<string, string>
            {
                { "TamañoBytes", excelBytes.Length.ToString() },
                { "NombreArchivo", nombreArchivo },
                { ClaveIdCompania, idCompania.ToString() }
            });

            return File(excelBytes, tipoContenido, nombreArchivo);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al generar la plantilla Excel", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionDescargarPlantillaExcel },
                { ClaveIdCompania, idCompania.ToString() }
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
            _loggerEventGrid.Info(MensajeUsuarioNoEncontrado, new Dictionary<string, string>
            {
                { ClaveAccion, AccionObtenerUsuarioPorId },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorUsuarioNoEncontrado }
            });
            return this.NotFound(MensajeUsuarioNoEncontrado, new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuario por ID", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionObtenerUsuarioPorId },
                { ClaveIdUsuario, id.ToString() }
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
                    { ClaveAccion, AccionCrearUsuario },
                    { ClaveError, ErrorIdCompaniaNoEncontrado }
                });
                return this.BadRequest("IdCompania requerido", "No se encontró información de compañía en el token y no se proporcionó en el request");
            }

            // Crear DTO con IdCompania
            var dtoConCompania = dto with { IdCompania = idCompaniaFinal.Value };
            
            _loggerEventGrid.Info("Solicitud de creación de usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearUsuario },
                { "Correo", dto.Correo },
                { ClaveIdCompania, idCompaniaFinal.Value.ToString() }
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
                { ClaveAccion, AccionCrearUsuario },
                { ClaveError, ErrorValidacionDominio },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadYaExisteExcepcion ex)
        {
            _loggerEventGrid.Info("Usuario ya existe", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearUsuario },
                { ClaveError, ErrorUsuarioYaExiste },
                { ClaveMensaje, ex.Message }
            });
            var respuesta = RespuestaApi.Error(409, "El usuario ya existe", new List<string> { ex.Message });
            return new ObjectResult(respuesta) { StatusCode = 409 };
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            _loggerEventGrid.Info("Entidad no encontrada al crear usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearUsuario },
                { ClaveError, ErrorEntidadNoEncontrada },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Entidad no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear usuario", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearUsuario }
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
            _loggerEventGrid.Info(MensajeUsuarioNoEncontrado, new Dictionary<string, string>
            {
                { ClaveAccion, AccionActualizarUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorUsuarioNoEncontrado }
            });
            return this.NotFound(MensajeUsuarioNoEncontrado, new List<string> { ex.Message });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            _loggerEventGrid.Info("Error de validación al actualizar usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionActualizarUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorValidacionDominio },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadYaExisteExcepcion ex)
        {
            _loggerEventGrid.Info("Conflicto al actualizar usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionActualizarUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorConflicto },
                { ClaveMensaje, ex.Message }
            });
            var respuesta = RespuestaApi.Error(409, "Conflicto de datos", new List<string> { ex.Message });
            return new ObjectResult(respuesta) { StatusCode = 409 };
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            _loggerEventGrid.Info("Entidad no encontrada al actualizar usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionActualizarUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorEntidadNoEncontrada },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Entidad no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar usuario", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionActualizarUsuario },
                { ClaveIdUsuario, id.ToString() }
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
            _loggerEventGrid.Info(MensajeUsuarioNoEncontrado, new Dictionary<string, string>
            {
                { ClaveAccion, AccionCambiarEstadoUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorUsuarioNoEncontrado }
            });
            return this.NotFound(MensajeUsuarioNoEncontrado, new List<string> { ex.Message });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            _loggerEventGrid.Info("Error de validación al cambiar estado del usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCambiarEstadoUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorValidacionDominio },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al cambiar estado del usuario", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionCambiarEstadoUsuario },
                { ClaveIdUsuario, id.ToString() }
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
                    { ClaveAccion, AccionExportarUsuarios },
                    { ClaveError, ErrorNoHayDatos }
                });
                return this.BadRequest("No se encontraron usuarios para exportar", "No hay datos");
            }

            // Generar archivo Excel
            var excelBytes = _excelExportService.ExportarUsuarios(usuarios);

            // Generar nombre de archivo con fecha y hora
            var nombreArchivo = $"Usuarios_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            _loggerEventGrid.Info("Exportación completada", new Dictionary<string, string>
            {
                { ClaveAccion, AccionExportarUsuarios },
                { ClaveCantidadUsuarios, usuarios.Count.ToString() }
            });

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar usuarios a Excel", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionExportarUsuarios }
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
                { ClaveAccion, AccionObtenerUsuariosPorJerarquia },
                { ClaveIdCompaniaQueryParam, idCompania?.ToString() ?? ValorNull },
                { ClaveIdAffinityQueryParam, idAffinity?.ToString() ?? ValorNull },
                { ClaveIdAffinityHasValue, idAffinity.HasValue.ToString() }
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
                { ClaveAccion, AccionObtenerUsuariosPorJerarquia },
                { ClaveIdUsuarioAutenticado, idUsuarioAutenticado.ToString() },
                { ClaveIdCompania, idCompania?.ToString() ?? ValorDelToken },
                { ClaveIdAffinity, idAffinity?.ToString() ?? ValorNoProporcionado },
                { ClaveIdAffinityHasValue, idAffinity.HasValue.ToString() }
            });

            var resultado = await _obtenerUsuariosPorJerarquiaCasoDeUso.EjecutarAsync(
                idUsuarioAutenticado,
                solicitud,
                cancellationToken);

            _loggerEventGrid.Info("Usuarios obtenidos por jerarquía exitosamente", new Dictionary<string, string>
            {
                { ClaveCantidadUsuarios, resultado.Count.ToString() }
            });

            return this.Ok(resultado, "Usuarios obtenidos exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Info("Error de autenticación al obtener usuarios por jerarquía", new Dictionary<string, string>
            {
                { ClaveAccion, AccionObtenerUsuariosPorJerarquia },
                { ClaveError, ErrorUnauthorizedAccess },
                { ClaveMensaje, ex.Message }
            });
            var respuesta = RespuestaApi.Error(401, "Token inválido o no proporcionado", new List<string> { ex.Message });
            return new ObjectResult(respuesta) { StatusCode = 401 };
        }
        catch (InvalidOperationException ex)
        {
            _loggerEventGrid.Info("Error de operación al obtener usuarios por jerarquía", new Dictionary<string, string>
            {
                { ClaveAccion, AccionObtenerUsuariosPorJerarquia },
                { ClaveError, ErrorInvalidOperation },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Error de operación", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuarios por jerarquía", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionObtenerUsuariosPorJerarquia }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener usuarios por jerarquía");
        }
    }
}
