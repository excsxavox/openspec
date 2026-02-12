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

[ApiController]
[Route("api/usuarios/v1")]
[Produces("application/json")]
[Authorize]
public class UsuarioConsultaControlador : UsuarioControladorBase
{
    private readonly ListarUsuariosCasoDeUso _listarUsuariosCasoDeUso;
    private readonly ObtenerUsuarioCasoDeUso _obtenerUsuarioCasoDeUso;
    private readonly ObtenerUsuariosPorJerarquiaCasoDeUso _obtenerUsuariosPorJerarquiaCasoDeUso;

    /// <summary>
    /// Constructor del controlador de consultas de usuario
    /// </summary>
    /// <param name="listarUsuariosCasoDeUso">Caso de uso para listar usuarios</param>
    /// <param name="obtenerUsuarioCasoDeUso">Caso de uso para obtener usuario por ID</param>
    /// <param name="obtenerUsuariosPorJerarquiaCasoDeUso">Caso de uso para obtener usuarios por jerarquía</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="auditoria">Servicio de auditoría</param>
    public UsuarioConsultaControlador(
        ListarUsuariosCasoDeUso listarUsuariosCasoDeUso,
        ObtenerUsuarioCasoDeUso obtenerUsuarioCasoDeUso,
        ObtenerUsuariosPorJerarquiaCasoDeUso obtenerUsuariosPorJerarquiaCasoDeUso,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
        : base(loggerEventGrid, auditoria)
    {
        _listarUsuariosCasoDeUso = listarUsuariosCasoDeUso;
        _obtenerUsuarioCasoDeUso = obtenerUsuarioCasoDeUso;
        _obtenerUsuariosPorJerarquiaCasoDeUso = obtenerUsuariosPorJerarquiaCasoDeUso;
    }

    /// <summary>
    /// Lista usuarios con paginación y filtros opcionales
    /// </summary>
    /// <param name="page">Número de página (mínimo 1)</param>
    /// <param name="pageSize">Tamaño de página (entre 1 y 100)</param>
    /// <param name="idCompania">ID de la compañía (requerido). Filtra usuarios en Usuario API y perfiles en Perfil API (tablas Perfil y PerfilUsuario)</param>
    /// <param name="idPerfiles">Filtro por IDs de perfiles (opcional). Acepta múltiples valores.
    /// Ejemplo: ?idPerfiles=guid1&idPerfiles=guid2 o ?idPerfiles=guid1,guid2</param>
    /// <param name="perfil">Alias para idPerfiles (opcional). Si se proporciona, se convierte a idPerfiles.
    /// Ejemplo: ?perfil=guid1</param>
    /// <param name="estado">Filtro por estado: ACTIVO o INACTIVO (opcional)</param>
    /// <param name="identificacion">Filtro por identificación - búsqueda parcial (opcional)</param>
    /// <param name="correo">Filtro por correo - búsqueda parcial (opcional)</param>
    /// <param name="busqueda">Búsqueda general que filtra por nombres, apellidos, identificación y correo (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista paginada de usuarios</returns>
    /// <response code="200">Lista de usuarios obtenida exitosamente</response>
    /// <response code="400">Error de validación en los parámetros</response>
    /// <remarks>
    /// Ejemplos de uso:
    /// 
    /// - Listar todos: GET /usuarios?idCompania=guid&page=1&pageSize=10
    /// - Filtrar por perfil: GET /usuarios?idCompania=guid&idPerfiles=guid1&page=1&pageSize=10
    /// - Filtrar por perfil (alias): GET /usuarios?idCompania=guid&perfil=guid1&page=1&pageSize=10
    /// - Múltiples perfiles: GET /usuarios?idCompania=guid&idPerfiles=guid1&idPerfiles=guid2&page=1&pageSize=10
    /// - Todos los filtros: GET /usuarios?idCompania=guid&idPerfiles=guid1&estado=ACTIVO&identificacion=123&page=1&pageSize=10
    /// - Búsqueda general: GET /usuarios?idCompania=guid&busqueda=Juan&page=1&pageSize=10
    /// 
    /// IMPORTANTE: El idCompania es obligatorio y se usa para:
    /// 1. Filtrar usuarios en la tabla Usuarios (Usuario API)
    /// 2. Filtrar perfiles en la tabla Perfil (Perfil API)
    /// 3. Filtrar relaciones usuario-perfil en la tabla PerfilUsuario (Perfil API)
    /// Si se proporciona idPerfiles o perfil, solo se retornarán usuarios que tengan AL MENOS UNO de los perfiles especificados en la compañía indicada.
    /// El parámetro 'busqueda' realiza una búsqueda parcial en los campos: nombres, apellidos, identificación y correo electrónico.
    /// </remarks>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<UsuariosPaginadosRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        [FromQuery] ListarUsuariosSolicitud solicitud,
        [FromQuery] Guid? perfil = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            solicitud = UsuarioConsultaControlador.MapearPerfilAIdPerfiles(solicitud, perfil);

            var errorValidacion = ValidarParametrosPaginacion(solicitud);
            if (errorValidacion != null)
            {
                return errorValidacion;
            }

            errorValidacion = ValidarIdCompania(solicitud);
            if (errorValidacion != null)
            {
                return errorValidacion;
            }

            errorValidacion = ValidarIdPerfiles(solicitud);
            if (errorValidacion != null)
            {
                return errorValidacion;
            }

            RegistrarLogListado(solicitud);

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

    private static ListarUsuariosSolicitud MapearPerfilAIdPerfiles(ListarUsuariosSolicitud solicitud, Guid? perfil)
    {
        if (!perfil.HasValue || perfil.Value == Guid.Empty)
        {
            return solicitud;
        }

        if (solicitud.IdPerfiles == null || solicitud.IdPerfiles.Count == 0)
        {
            return solicitud with { IdPerfiles = new List<Guid> { perfil.Value } };
        }

        if (!solicitud.IdPerfiles.Contains(perfil.Value))
        {
            var perfilesActualizados = new List<Guid>(solicitud.IdPerfiles) { perfil.Value };
            return solicitud with { IdPerfiles = perfilesActualizados };
        }

        return solicitud;
    }

    private IActionResult? ValidarParametrosPaginacion(ListarUsuariosSolicitud solicitud)
    {
        if (solicitud.Page < 1)
        {
            return this.BadRequest("El número de página debe ser mayor a 0", "Parámetro 'page' inválido");
        }

        if (solicitud.PageSize < 1 || solicitud.PageSize > 100)
        {
            return this.BadRequest("El tamaño de página debe estar entre 1 y 100", "Parámetro 'pageSize' inválido");
        }

        return null;
    }

    private IActionResult? ValidarIdCompania(ListarUsuariosSolicitud solicitud)
    {
        if (solicitud.IdCompania == Guid.Empty)
        {
            return this.BadRequest(
                "El IdCompania es requerido y debe ser un GUID válido",
                "Parámetro 'idCompania' inválido");
        }

        return null;
    }

    private IActionResult? ValidarIdPerfiles(ListarUsuariosSolicitud solicitud)
    {
        if (solicitud.IdPerfiles == null || solicitud.IdPerfiles.Count == 0)
        {
            return null;
        }

        if (solicitud.IdPerfiles.Any(id => id == Guid.Empty))
        {
            return this.BadRequest("Los IDs de perfiles deben ser GUIDs válidos", "Parámetro 'idPerfiles' inválido");
        }

        return null;
    }

    private void RegistrarLogListado(ListarUsuariosSolicitud solicitud)
    {
        if (solicitud.IdPerfiles != null && solicitud.IdPerfiles.Count > 0)
        {
            _loggerEventGrid.Info("Listando usuarios con filtro de perfiles", new Dictionary<string, string>
            {
                { ClaveAccion, AccionListarUsuarios },
                { ClaveIdCompania, solicitud.IdCompania.ToString() },
                { "CantidadPerfiles", solicitud.IdPerfiles.Count.ToString() },
                { "Perfiles", string.Join(", ", solicitud.IdPerfiles) }
            });
        }
        else
        {
            _loggerEventGrid.Info("Listando usuarios por compañía", new Dictionary<string, string>
            {
                { ClaveAccion, AccionListarUsuarios },
                { ClaveIdCompania, solicitud.IdCompania.ToString() }
            });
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
        catch (UsuarioNoEncontradoException ex)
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
