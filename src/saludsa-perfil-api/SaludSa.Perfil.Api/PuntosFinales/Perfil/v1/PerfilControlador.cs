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
[ValidarPaginacion] // Valida automáticamente los parámetros de paginación en los endpoints
[Route("api/perfil/v1")]
[Produces("application/json")]
public class PerfilControlador : ControllerBase
{
    private readonly CasosDeUsoPerfilOpciones _casosDeUso;
    private readonly ILogger<PerfilControlador> _logger;

    // Constantes para literales repetidos (S1192)
    private const string MensajeErrorValidacion = "Error de validación";

    public PerfilControlador(
        CasosDeUsoPerfilOpciones casosDeUso,
        ILogger<PerfilControlador> logger)
    {
        _casosDeUso = casosDeUso ?? throw new ArgumentNullException(nameof(casosDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Obtiene el menú completo del usuario autenticado basado en su perfil activo.
    /// </summary>
    /// <remarks>
    /// Obtiene el ID del usuario desde el token JWT y retorna el menú completo basado en su perfil activo.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// 
    /// El menú se construye a partir de los componentes UI asignados al perfil del usuario,
    /// organizados en una estructura jerárquica recursiva. Solo se incluyen componentes visibles.
    /// </remarks>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Menú obtenido exitosamente"
    /// - data: Lista de MenuItemDto con estructura jerárquica recursiva. Cada MenuItemDto contiene:
    ///   - Id (Guid): ID único del componente
    ///   - Codigo (string): Código identificador del componente
    ///   - Label (string): Etiqueta/nombre del componente
    ///   - Icon (string?): Icono del componente (opcional)
    ///   - Route (string?): Ruta del componente (opcional)
    ///   - Orden (int): Orden de visualización
    ///   - EsVisible (bool): Indica si el componente es visible
    ///   - Children (List&lt;MenuItemDto&gt;): Lista recursiva de componentes hijos
    /// - errors: null
    /// </returns>
    /// <response code="200">Menú obtenido exitosamente. Retorna RespuestaApi con lista de MenuItemDto en formato jerárquico recursivo basado en el perfil del usuario.</response>
    /// <response code="401">Token inválido o no proporcionado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 401
    /// - message: "Token inválido o no proporcionado"
    /// - data: null
    /// - errors: Lista con el mensaje de error de autenticación
    /// </response>
    /// <response code="404">No se encontró perfil activo para el usuario. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: Mensaje de error descriptivo
    /// - data: null
    /// - errors: null
    /// </response>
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

            var resultado = await _casosDeUso.ObtenerMenuUsuario.EjecutarAsync(idUsuario, cancellationToken);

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
    /// </summary>
    /// <remarks>
    /// Retorna una lista de perfiles del sistema. Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25,
    /// la respuesta será paginada. Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// 
    /// Los resultados se ordenan por código de perfil de forma ascendente.
    /// Solo se incluyen perfiles no eliminados (soft delete).
    /// </remarks>
    /// <param name="idCompania">Filtro opcional por ID de compañía (Guid?). Si se proporciona, solo retorna perfiles de esa compañía.</param>
    /// <param name="pagina">Número de página solicitada (int?, inicia en 1). Opcional, null si no hay paginación.
    /// Si se proporciona, también debe proporcionarse tamanoPagina.</param>
    /// <param name="tamanoPagina">Cantidad de registros por página (int?). Opcional, null si no hay paginación.
    /// Si se proporciona, también debe proporcionarse pagina.</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que puede ser de dos tipos:
    /// 
    /// 1. Con paginación (cuando se proporcionan pagina y tamanoPagina):
    /// - success: true
    /// - statusCode: 200
    /// - message: "Consulta exitosa"
    /// - data: DatosPaginados con:
    ///   - datos: Lista de PerfilItemDto
    ///   - totalRegistros: Total de perfiles que cumplen el filtro
    ///   - pagina: Número de página actual
    ///   - tamanoPagina: Tamaño de página solicitado
    ///   - totalPaginas: Total de páginas calculado
    /// - errors: null
    /// 
    /// 2. Sin paginación (cuando NO se proporcionan pagina y tamanoPagina):
    /// - success: true
    /// - statusCode: 200
    /// - message: "Consulta exitosa"
    /// - data: Lista directa de PerfilItemDto
    /// - errors: null
    /// 
    /// Cada PerfilItemDto incluye:
    /// - IdPerfil (Guid): ID único del perfil
    /// - CodigoPerfil (string): Código identificador del perfil
    /// - NombrePerfil (string): Nombre del perfil
    /// - DescripcionPerfil (string?): Descripción del perfil (opcional)
    /// - Activo (bool): Estado activo del perfil
    /// - IdCompania (Guid): ID de la compañía (IdTenant de CompaniaNegocio)
    /// - IdAffinity (int?): ID Affinity (opcional)
    /// </returns>
    /// <response code="200">Lista de perfiles obtenida exitosamente. Retorna RespuestaApi con DatosPaginados cuando se solicita paginación, o lista directa cuando no hay paginación.</response>
    /// <response code="400">Error de validación en los parámetros de paginación. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: "Error de validación"
    /// - data: null
    /// - errors: Lista de errores específicos (ej: "La página debe ser mayor a 0", "El tamaño de página debe ser mayor a 0")
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al listar los perfiles del sistema"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
            var respuestaRepositorio = await _casosDeUso.ListarPerfiles.EjecutarAsync(
                idCompania,
                pagina,
                tamanoPagina,
                cancellationToken);

            // El método de extensión recibe solo la respuesta del repositorio y construye automáticamente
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
    /// </summary>
    /// <remarks>
    /// Permite buscar perfiles aplicando múltiples filtros simultáneos. Si se proporcionan query params
    /// ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada. Si NO se proporcionan, se retornan todos
    /// los datos sin paginación.
    /// 
    /// Filtros disponibles:
    /// - idCompania: Filtra por ID de compañía
    /// - nombre: Búsqueda parcial por nombre (case-insensitive, busca coincidencias parciales)
    /// - esActivo: Filtra por estado activo (true = solo activos, false = solo inactivos, null = todos)
    /// 
    /// Los resultados se ordenan por código de perfil de forma ascendente.
    /// Solo se incluyen perfiles no eliminados (soft delete).
    /// </remarks>
    /// <param name="idCompania">Filtro opcional por ID de compañía (Guid?). Si se proporciona, solo retorna perfiles de esa compañía.</param>
    /// <param name="nombre">Filtro opcional por nombre de perfil (string?). Búsqueda parcial, case-insensitive. Busca coincidencias en cualquier parte del nombre.</param>
    /// <param name="esActivo">Filtro opcional por estado activo (bool?). true = solo activos, false = solo inactivos, null = todos los estados.</param>
    /// <param name="pagina">Número de página solicitada (int?, inicia en 1). Opcional, null si no hay paginación.
    /// Si se proporciona, también debe proporcionarse tamanoPagina.</param>
    /// <param name="tamanoPagina">Cantidad de registros por página (int?). Opcional, null si no hay paginación.
    /// Si se proporciona, también debe proporcionarse pagina.</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que puede ser de dos tipos:
    /// 
    /// 1. Con paginación (cuando se proporcionan pagina y tamanoPagina):
    /// - success: true
    /// - statusCode: 200
    /// - message: "Consulta exitosa"
    /// - data: DatosPaginados con:
    ///   - datos: Lista de PerfilItemDto filtrados
    ///   - totalRegistros: Total de perfiles que cumplen los filtros
    ///   - pagina: Número de página actual
    ///   - tamanoPagina: Tamaño de página solicitado
    ///   - totalPaginas: Total de páginas calculado
    /// - errors: null
    /// 
    /// 2. Sin paginación (cuando NO se proporcionan pagina y tamanoPagina):
    /// - success: true
    /// - statusCode: 200
    /// - message: "Consulta exitosa"
    /// - data: Lista directa de PerfilItemDto filtrados
    /// - errors: null
    /// 
    /// Cada PerfilItemDto incluye:
    /// - IdPerfil (Guid): ID único del perfil
    /// - CodigoPerfil (string): Código identificador del perfil
    /// - NombrePerfil (string): Nombre del perfil
    /// - DescripcionPerfil (string?): Descripción del perfil (opcional)
    /// - Activo (bool): Estado activo del perfil
    /// - IdCompania (Guid): ID de la compañía (IdTenant de CompaniaNegocio)
    /// - IdAffinity (int?): ID Affinity (opcional)
    /// </returns>
    /// <response code="200">Lista de perfiles obtenida exitosamente. Retorna RespuestaApi con DatosPaginados cuando se solicita paginación, o lista directa cuando no hay paginación. Los resultados están filtrados según los parámetros proporcionados.</response>
    /// <response code="400">Error de validación en los parámetros de paginación. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: "Error de validación"
    /// - data: null
    /// - errors: Lista de errores específicos (ej: "La página debe ser mayor a 0", "El tamaño de página debe ser mayor a 0")
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al buscar los perfiles del sistema"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
            var respuestaRepositorio = await _casosDeUso.BuscarPerfiles.EjecutarAsync(
                idCompania,
                nombre,
                esActivo,
                pagina,
                tamanoPagina,
                cancellationToken);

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
    /// </summary>
    /// <remarks>
    /// Retorna el detalle completo de un perfil específico, incluyendo todos sus componentes UI relacionados.
    /// Los datos de los componentes se obtienen vía gRPC desde el servicio de Menú.
    /// Solo se incluyen componentes activos y visibles según la configuración del perfil.
    /// </remarks>
    /// <param name="idPerfil">ID único del perfil a obtener (Guid)</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Perfil obtenido exitosamente"
    /// - data: PerfilDetalleCompletoDto con:
    ///   - IdPerfil (Guid): ID único del perfil
    ///   - CodigoPerfil (string): Código identificador del perfil
    ///   - NombrePerfil (string): Nombre del perfil
    ///   - DescripcionPerfil (string?): Descripción del perfil (opcional)
    ///   - IdCompania (Guid): ID de la compañía (IdTenant de CompaniaNegocio)
    ///   - Activo (bool): Estado activo del perfil
    ///   - ComponentesUI (List): Lista de PerfilComponenteUIDto con:
    ///     - IdPerfilComponente (Guid): ID de la relación perfil-componente
    ///     - IdComponenteUI (Guid): ID del componente UI
    ///     - CodigoComponente (string): Código del componente
    ///     - NombreComponente (string): Nombre del componente
    ///     - Ruta (string?): Ruta del componente (opcional)
    ///     - Icono (string?): Icono del componente (opcional)
    ///     - Orden (int): Orden de visualización
    ///     - EsVisibleComponente (bool): Visibilidad del componente
    ///     - IdComponentePadre (Guid?): ID del componente padre (opcional)
    ///     - EsVisiblePerfil (bool): Visibilidad configurada en el perfil
    ///     - Activo (bool): Estado activo de la relación
    /// - errors: null
    /// </returns>
    /// <response code="200">Perfil obtenido exitosamente. Retorna RespuestaApi con PerfilDetalleCompletoDto en la propiedad data, incluyendo todos los componentes UI relacionados.</response>
    /// <response code="404">Perfil no encontrado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: "Perfil no encontrado"
    /// - data: null
    /// - errors: Lista con mensaje descriptivo del error
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al obtener el perfil"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
            var resultado = await _casosDeUso.ObtenerPerfilPorId.EjecutarAsync(idPerfil, cancellationToken);

            return this.Ok(resultado, "Perfil obtenido exitosamente");
        }
        catch (EntidadNoEncontradaException ex)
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
    /// </summary>
    /// <remarks>
    /// Crea un nuevo perfil en el sistema con los componentes UI especificados. Si IdCompania no se proporciona
    /// en la solicitud, se tomará automáticamente del token JWT.
    /// 
    /// Validaciones:
    /// - CodigoPerfil es requerido y debe ser único dentro de la compañía
    /// - NombrePerfil es requerido
    /// - IdCompania debe estar presente (en la solicitud o en el token JWT)
    /// - Los componentes UI deben existir en el sistema (validación vía gRPC)
    /// - Los componentes deben ser visibles según su configuración base
    /// 
    /// El usuario de auditoría se obtiene del token JWT o se usa "sistema" si no está disponible.
    /// </remarks>
    /// <param name="solicitud">Datos del perfil a crear (CrearPerfilSolicitud). Debe incluir:
    /// - CodigoPerfil (string requerido): Código único del perfil dentro de la compañía
    /// - NombrePerfil (string requerido): Nombre descriptivo del perfil
    /// - DescripcionPerfil (string opcional): Descripción detallada del perfil
    /// - IdCompania (Guid? opcional): ID de la compañía. Si no se proporciona, se toma del token JWT
    /// - Activo (bool requerido): Estado inicial del perfil
    /// - ComponentesUI (List requerido): Lista de ComponenteUICrearDto con:
    ///   - IdComponenteUI (Guid requerido): ID del componente UI a asignar
    ///   - EsVisible (bool requerido): Indica si el componente es visible en este perfil
    /// </param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 201 Created que incluye:
    /// - success: true
    /// - statusCode: 201
    /// - message: "Perfil creado exitosamente"
    /// - data: PerfilCreadoDto con:
    ///   - IdPerfil (Guid): ID único generado para el perfil
    ///   - CodigoPerfil (string): Código del perfil creado
    ///   - NombrePerfil (string): Nombre del perfil creado
    ///   - IdCompania (Guid): ID de la compañía asignada
    ///   - Activo (bool): Estado activo del perfil
    ///   - TotalComponentesAsignados (int): Cantidad de componentes UI asignados al perfil
    /// - errors: null
    /// </returns>
    /// <response code="201">Perfil creado exitosamente. Retorna RespuestaApi con PerfilCreadoDto en la propiedad data. El header Location contiene la URL para obtener el perfil creado.</response>
    /// <response code="400">Error de validación. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: "El perfil ya existe" o "Error de validación"
    /// - data: null
    /// - errors: Lista de errores específicos (ej: "El código de perfil ya existe", "Los componentes especificados no existen", "Los componentes no son visibles", "IdCompania faltante")
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al crear el perfil"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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
            
            var resultado = await _casosDeUso.CrearPerfil.EjecutarAsync(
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
        catch (EntidadYaExisteException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Intento de crear perfil duplicado: {Mensaje}", ex.Message);
            }
            return this.BadRequest("El perfil ya existe", ex.Message);
        }
        catch (ValidacionDominioException ex)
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
    /// </summary>
    /// <remarks>
    /// Actualiza los datos de un perfil existente y sincroniza sus componentes UI. El IdCompania siempre
    /// se toma del token JWT y no puede ser modificado.
    /// 
    /// Comportamiento de sincronización de componentes:
    /// - Los componentes que vienen en la solicitud se crean o actualizan según corresponda
    /// - Los componentes que NO vienen en la solicitud se desactivan (soft delete)
    /// - Solo se pueden asignar componentes que existan y sean visibles
    /// 
    /// Validaciones:
    /// - El IdPerfil de la ruta debe coincidir con el del cuerpo de la solicitud
    /// - Los componentes UI deben existir en el sistema (validación vía gRPC)
    /// - Los componentes deben ser visibles según su configuración base
    /// - El nombre del perfil no puede duplicarse con otro perfil de la misma compañía
    /// 
    /// El usuario de auditoría se obtiene del token JWT o se usa "sistema" si no está disponible.
    /// </remarks>
    /// <param name="idPerfil">ID único del perfil a actualizar (Guid). Debe coincidir con el IdPerfil del cuerpo.</param>
    /// <param name="solicitud">Datos del perfil a actualizar (ActualizarPerfilSolicitud). Debe incluir:
    /// - IdPerfil (Guid requerido): ID del perfil (debe coincidir con el de la ruta)
    /// - NombrePerfil (string requerido): Nuevo nombre del perfil
    /// - DescripcionPerfil (string opcional): Nueva descripción del perfil
    /// - Activo (bool requerido): Nuevo estado activo del perfil
    /// - ComponentesUI (List requerido): Lista completa de ComponenteUICrearDto con todos los componentes que deben estar activos:
    ///   - IdComponenteUI (Guid requerido): ID del componente UI
    ///   - EsVisible (bool requerido): Visibilidad del componente en este perfil
    /// </param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Perfil actualizado exitosamente"
    /// - data: PerfilActualizadoDto con:
    ///   - IdPerfil (Guid): ID del perfil actualizado
    ///   - CodigoPerfil (string): Código del perfil (sin cambios)
    ///   - NombrePerfil (string): Nombre actualizado del perfil
    ///   - IdCompania (Guid): ID de la compañía (sin cambios)
    ///   - Activo (bool): Estado activo actualizado
    ///   - TotalComponentesAsignados (int): Total de componentes asignados después de la actualización
    ///   - ComponentesCreados (int): Cantidad de nuevas relaciones creadas
    ///   - ComponentesActualizados (int): Cantidad de relaciones modificadas
    /// - errors: null
    /// </returns>
    /// <response code="200">Perfil actualizado exitosamente. Retorna RespuestaApi con PerfilActualizadoDto en la propiedad data, incluyendo estadísticas de cambios en los componentes.</response>
    /// <response code="400">Error de validación. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: "El IdPerfil de la ruta no coincide con el del cuerpo", "El perfil ya existe" o "Error de validación"
    /// - data: null
    /// - errors: Lista de errores específicos (ej: "Los componentes especificados no existen", "Los componentes no son visibles")
    /// </response>
    /// <response code="404">Perfil no encontrado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: "Perfil no encontrado"
    /// - data: null
    /// - errors: Lista con mensaje descriptivo del error
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al actualizar el perfil"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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

            var resultado = await _casosDeUso.ActualizarPerfil.EjecutarAsync(
                solicitud,
                idCompaniaDelToken,
                usuarioAuditoria,
                cancellationToken);


            return this.Ok(resultado, "Perfil actualizado exitosamente");
        }
        catch (EntidadNoEncontradaException ex)
        {
            var idPerfilSolicitud = solicitud.IdPerfil;
            var mensajeEx = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Perfil no encontrado: {IdPerfil}", idPerfilSolicitud);
            }
            return this.NotFound("Perfil no encontrado", new List<string> { mensajeEx });
        }
        catch (EntidadYaExisteException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Intento de actualizar perfil con datos duplicados: {Mensaje}", ex.Message);
            }
            return this.BadRequest("El perfil ya existe", ex.Message);
        }
        catch (ValidacionDominioException ex)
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
    /// </summary>
    /// <remarks>
    /// Permite activar o inactivar un perfil existente. El perfil se marca como activo o inactivo según
    /// el valor proporcionado. No se elimina físicamente de la base de datos (soft delete).
    /// 
    /// Cuando un perfil se inactiva:
    /// - Los usuarios con ese perfil asignado seguirán teniéndolo, pero el perfil no aparecerá en listados activos
    /// - El perfil puede reactivarse posteriormente
    /// 
    /// El usuario de auditoría se obtiene del token JWT o se usa "sistema" si no está disponible.
    /// </remarks>
    /// <param name="idPerfil">ID único del perfil a cambiar de estado (Guid)</param>
    /// <param name="solicitud">Solicitud con el estado deseado (CambiarEstadoPerfilSolicitud). Debe incluir:
    /// - Activo (bool requerido): true para activar el perfil, false para inactivarlo
    /// </param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Perfil activado exitosamente" o "Perfil inactivado exitosamente"
    /// - data: PerfilEstadoCambiadoDto con:
    ///   - IdPerfil (Guid): ID del perfil
    ///   - CodigoPerfil (string): Código del perfil
    ///   - NombrePerfil (string): Nombre del perfil
    ///   - Activo (bool): Nuevo estado activo del perfil
    /// - errors: null
    /// </returns>
    /// <response code="200">Estado del perfil cambiado exitosamente. Retorna RespuestaApi con PerfilEstadoCambiadoDto en la propiedad data y mensaje apropiado según la acción realizada.</response>
    /// <response code="400">Error de validación en la solicitud. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: "Error de validación"
    /// - data: null
    /// - errors: Lista de errores de validación específicos
    /// </response>
    /// <response code="404">Perfil no encontrado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 404
    /// - message: "Perfil no encontrado"
    /// - data: null
    /// - errors: Lista con mensaje descriptivo del error
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al cambiar el estado del perfil"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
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

            var resultado = await _casosDeUso.CambiarEstadoPerfil.EjecutarAsync(
                idPerfil,
                solicitud.Activo,
                usuarioAuditoria,
                cancellationToken);

            var mensaje = resultado.Activo 
                ? "Perfil activado exitosamente" 
                : "Perfil inactivado exitosamente";

            return this.Ok(resultado, mensaje);
        }
        catch (EntidadNoEncontradaException ex)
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

