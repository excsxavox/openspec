using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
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
    private readonly IObtenerUsuarioCasoDeUso _obtenerUsuarioCasoDeUso;
    private readonly IObtenerUsuariosPorLugaresCasoDeUso _obtenerUsuariosPorLugaresCasoDeUso;
    private readonly IObtenerUsuariosPorPerfilYLugaresCasoDeUso _obtenerUsuariosPorPerfilYLugaresCasoDeUso;
    private readonly IObtenerLugarPorIdAffinityCasoDeUso _obtenerLugarPorIdAffinityCasoDeUso;

    /// <summary>
    /// Constructor del controlador de consultas de usuario
    /// </summary>
    /// <param name="listarUsuariosCasoDeUso">Caso de uso para listar usuarios</param>
    /// <param name="obtenerUsuarioCasoDeUso">Caso de uso para obtener usuario por ID</param>
    /// <param name="obtenerUsuariosPorLugaresCasoDeUso">Caso de uso para obtener usuarios por lugares</param>
    /// <param name="obtenerUsuariosPorPerfilYLugaresCasoDeUso">Caso de uso para obtener usuarios por perfil y lugares</param>
    /// <param name="obtenerLugarPorIdAffinityCasoDeUso">Caso de uso para resolver IdAffinity (zonificación) a IdLugar (Guid)</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="auditoria">Servicio de auditoría</param>
    public UsuarioConsultaControlador(
        ListarUsuariosCasoDeUso listarUsuariosCasoDeUso,
        IObtenerUsuarioCasoDeUso obtenerUsuarioCasoDeUso,
        IObtenerUsuariosPorLugaresCasoDeUso obtenerUsuariosPorLugaresCasoDeUso,
        IObtenerUsuariosPorPerfilYLugaresCasoDeUso obtenerUsuariosPorPerfilYLugaresCasoDeUso,
        IObtenerLugarPorIdAffinityCasoDeUso obtenerLugarPorIdAffinityCasoDeUso,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
        : base(loggerEventGrid, auditoria)
    {
        _listarUsuariosCasoDeUso = listarUsuariosCasoDeUso;
        _obtenerUsuarioCasoDeUso = obtenerUsuarioCasoDeUso;
        _obtenerUsuariosPorLugaresCasoDeUso = obtenerUsuariosPorLugaresCasoDeUso;
        _obtenerUsuariosPorPerfilYLugaresCasoDeUso = obtenerUsuariosPorPerfilYLugaresCasoDeUso;
        _obtenerLugarPorIdAffinityCasoDeUso = obtenerLugarPorIdAffinityCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerLugarPorIdAffinityCasoDeUso));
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

            var resultado = await _listarUsuariosCasoDeUso.EjecutarAsync(solicitud, cancellationToken);

            return this.Ok(resultado, "Usuarios obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al listar usuarios", ex);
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
            _loggerEventGrid.Error("Usuario no encontrado", ex);
            return this.NotFound(MensajeUsuarioNoEncontrado, new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuario por ID", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el usuario");
        }
    }

    /// <summary>
    /// Obtiene usuarios por lugares especificados
    /// </summary>
    /// <param name="idCompania">ID de la compañía (opcional, si no viene se toma del token)</param>
    /// <param name="idLugares">Lista de IDs de lugares para filtrar usuarios</param>
    /// <param name="codigoComponenteUI">Opcional. Si se indica, solo se devuelven usuarios cuyo perfil tenga al menos un ComponenteUI con CodigoComponente en la lista. Acepta varios valores separados por coma (ej: GERENTE,COMISIONA)</param>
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
        [FromQuery] List<Guid>? idLugares = null,
        [FromQuery] string? codigoComponenteUI = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener usuario autenticado del token
            var idUsuarioAutenticado = User.ObtenerIdUsuario();

            // Crear solicitud
            var solicitud = new ObtenerUsuariosPorLugaresSolicitud(
                IdCompania: idCompania,
                IdLugares: idLugares ?? new List<Guid>(),
                CodigoComponenteUI: codigoComponenteUI
            );

            var resultado = await _obtenerUsuariosPorLugaresCasoDeUso.EjecutarAsync(
                idUsuarioAutenticado,
                solicitud,
                cancellationToken);

            return this.Ok(resultado, "Usuarios obtenidos exitosamente");
        }
        catch (InvalidOperationException ex)
        {
            _loggerEventGrid.Error("Error de operación al obtener usuarios por lugares", ex);
            return this.BadRequest("Error de operación", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuarios por lugares", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener usuarios por lugares");
        }
    }

    /// <summary>
    /// Obtiene usuarios por perfil y lugares especificados
    /// </summary>
    /// <param name="idCompania">ID de la compañía (opcional, si no viene se toma del token)</param>
    /// <param name="idPerfil">Uno o más IDs de perfil (repetir el parámetro para varios). Ej: idPerfil=guid1&amp;idPerfil=guid2</param>
    /// <param name="idLugares">Lista de IDs de lugares: acepta Guid o IdAffinity (numérico) enviado por zonificación en el frontend</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios con idUsuario, idAffinity, nombres y apellidos que tienen el perfil y pertenecen a los lugares especificados</returns>
    /// <response code="200">Usuarios obtenidos exitosamente</response>
    /// <response code="400">Error de validación en los parámetros</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    [HttpGet("por-perfil-y-lugares")]
    [ProducesResponseType(typeof(RespuestaApi<List<UsuarioJerarquiaRespuesta>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ObtenerPorPerfilYLugares(
        [FromQuery] Guid? idCompania = null,
        [FromQuery] List<Guid>? idPerfil = null,
        [FromQuery] List<string>? idLugares = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener usuario autenticado del token
            var idUsuarioAutenticado = User.ObtenerIdUsuario();

            // Validar que se proporcionó al menos un perfil (soporta uno o varios: idPerfil=guid1&idPerfil=guid2)
            if (idPerfil == null || idPerfil.Count == 0)
            {
                return this.BadRequest("Se requiere al menos un idPerfil (GUID válido). Para varios perfiles, repetir el parámetro idPerfil.", "Parámetro 'idPerfil' inválido");
            }

            var idPerfilesValidos = idPerfil.Where(g => g != Guid.Empty).Distinct().ToList();
            if (idPerfilesValidos.Count == 0)
            {
                return this.BadRequest("El idPerfil debe ser un GUID válido", "Parámetro 'idPerfil' inválido");
            }

            // Resolver idLugares: el frontend de zonificación envía IdAffinity (numérico); el API trabaja con Guid. Aceptamos ambos.
            var idLugaresGuid = await ResolverIdLugaresAsync(idLugares, cancellationToken);

            // Crear solicitud
            var solicitud = new ObtenerUsuariosPorPerfilYLugaresSolicitud(
                IdPerfiles: idPerfilesValidos,
                IdCompania: idCompania,
                IdLugares: idLugaresGuid
            );

            var resultado = await _obtenerUsuariosPorPerfilYLugaresCasoDeUso.EjecutarAsync(
                idUsuarioAutenticado,
                solicitud,
                cancellationToken);

            return this.Ok(resultado, "Usuarios obtenidos exitosamente");
        }
        catch (InvalidOperationException ex)
        {
            _loggerEventGrid.Error("Error de operación al obtener usuarios por perfil y lugares", ex);
            return this.BadRequest("Error de operación", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuarios por perfil y lugares", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener usuarios por perfil y lugares");
        }
    }

    /// <summary>
    /// Convierte la lista de idLugares (strings) a List&lt;Guid&gt;.
    /// Acepta valores como Guid o como IdAffinity (numérico) enviados por zonificación en el frontend; en ese caso los resuelve a IdLugar (Guid).
    /// </summary>
    private async Task<List<Guid>> ResolverIdLugaresAsync(List<string>? idLugares, CancellationToken cancellationToken)
    {
        if (idLugares == null || idLugares.Count == 0)
        {
            return new List<Guid>();
        }

        var resultado = new List<Guid>();
        var idsAgregados = new HashSet<Guid>();

        foreach (var valor in idLugares)
        {
            var guid = await ResolverUnIdLugarAsync(valor, cancellationToken);
            if (guid.HasValue && idsAgregados.Add(guid.Value))
            {
                resultado.Add(guid.Value);
            }
        }

        return resultado;
    }

    /// <summary>
    /// Resuelve un valor (Guid o IdAffinity) a IdLugar (Guid), o null si no es válido.
    /// </summary>
    private async Task<Guid?> ResolverUnIdLugarAsync(string? valor, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        if (Guid.TryParse(valor, out var guid) && guid != Guid.Empty)
        {
            return guid;
        }

        if (int.TryParse(valor, out var idAffinity) && idAffinity > 0)
        {
            var lugar = await _obtenerLugarPorIdAffinityCasoDeUso.EjecutarAsync(idAffinity, cancellationToken);
            return lugar?.IdLugar;
        }

        return null;
    }
}
