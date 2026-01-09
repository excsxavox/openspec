using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Cliente.v1;

/// <summary>
/// Controlador para gestión de personas
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/clientes/personas")]
[Produces("application/json")]
public class PersonaControlador : ControllerBase
{
    private readonly ILogger<PersonaControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly ConsultarPersonasCasoDeUso _consultarCasoDeUso;
    private readonly ObtenerPersonaCasoDeUso _obtenerCasoDeUso;
    private readonly CrearPersonaCasoDeUso _crearCasoDeUso;
    private readonly ActualizarPersonaCasoDeUso _actualizarCasoDeUso;
    private readonly EliminarPersonaCasoDeUso _eliminarCasoDeUso;

    public PersonaControlador(
        ILogger<PersonaControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ConsultarPersonasCasoDeUso consultarCasoDeUso,
        ObtenerPersonaCasoDeUso obtenerCasoDeUso,
        CrearPersonaCasoDeUso crearCasoDeUso,
        ActualizarPersonaCasoDeUso actualizarCasoDeUso,
        EliminarPersonaCasoDeUso eliminarCasoDeUso)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
        _obtenerCasoDeUso = obtenerCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerCasoDeUso));
        _crearCasoDeUso = crearCasoDeUso ?? throw new ArgumentNullException(nameof(crearCasoDeUso));
        _actualizarCasoDeUso = actualizarCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarCasoDeUso));
        _eliminarCasoDeUso = eliminarCasoDeUso ?? throw new ArgumentNullException(nameof(eliminarCasoDeUso));
    }

    /// <summary>
    /// Consulta personas con filtros opcionales y paginación opcional
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<PersonaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<PersonaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarPersonas(
        [FromQuery] ConsultarPersonasRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de personas", new Dictionary<string, string>
            {
                { "Accion", "ConsultarPersonas" },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() }
            });

            // Obtener IdCompania del token JWT
            var idCompania = User.ObtenerIdCompania()
                ?? throw new UnauthorizedAccessException("IdCompania no encontrado en el token");

            var respuestaRepositorio = await _consultarCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta completada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al consultar personas", ex);
            _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar personas", ex);
            _logger.LogError(ex, "Error al consultar personas: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar personas");
        }
    }

    /// <summary>
    /// Obtiene una persona por su ID
    /// </summary>
    [HttpGet("{idPersona}")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerPersonaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPersona(
        Guid idPersona,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerPersonaRequest(IdPersona: idPersona);
            var resultado = await _obtenerCasoDeUso.EjecutarAsync(request, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.NotFound("Persona no encontrada", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Persona obtenida exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener persona", ex);
            _logger.LogError(ex, "Error al obtener persona: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener persona");
        }
    }

    /// <summary>
    /// Crea una nueva persona
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<CrearPersonaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearPersona(
        [FromBody] CrearPersonaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de persona", new Dictionary<string, string>
            {
                { "Accion", "CrearPersona" },
                { "NumeroIdentificacion", request.NumeroIdentificacion }
            });

            // Obtener del token JWT
            var idCompania = User.ObtenerIdCompania()
                ?? throw new UnauthorizedAccessException("IdCompania no encontrado en el token");
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _crearCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al crear persona", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Persona creada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al crear persona", ex);
            _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear persona", ex);
            _logger.LogError(ex, "Error al crear persona: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al crear persona");
        }
    }

    /// <summary>
    /// Actualiza una persona existente
    /// </summary>
    [HttpPut("{idPersona}")]
    [ProducesResponseType(typeof(RespuestaApi<ActualizarPersonaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarPersona(
        Guid idPersona,
        [FromBody] ActualizarPersonaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.IdPersonas != idPersona)
            {
                return this.BadRequest("El ID de la ruta no coincide con el del body");
            }

            // Obtener del token JWT
            var idCompania = User.ObtenerIdCompania()
                ?? throw new UnauthorizedAccessException("IdCompania no encontrado en el token");
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _actualizarCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Persona no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al actualizar persona", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Persona actualizada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al actualizar persona", ex);
            _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar persona", ex);
            _logger.LogError(ex, "Error al actualizar persona: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar persona");
        }
    }

    /// <summary>
    /// Elimina (soft delete) una persona
    /// </summary>
    [HttpDelete("{idPersona}")]
    [ProducesResponseType(typeof(RespuestaApi<EliminarPersonaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EliminarPersona(
        Guid idPersona,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new EliminarPersonaRequest(IdPersona: idPersona);

            // Obtener del token JWT
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _eliminarCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Persona no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al eliminar persona", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Persona eliminada exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al eliminar persona", ex);
            _logger.LogError(ex, "Error al eliminar persona: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al eliminar persona");
        }
    }
}
