using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.CasosDeUso;
using SaludSa.Ventas.Infraestructura.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Cliente.v1;

/// <summary>
/// Controlador para gesti?n orquestada de personas completas (Persona + Cliente + Contactos)
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/personas")]
[Produces("application/json")]
public class PersonasControlador : ControllerBase
{
    private readonly ILogger<PersonasControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly GuardarPersonaCompletaCasoDeUso _guardarPersonaCompletaCasoDeUso;
    private readonly ActualizarPersonaCompletaCasoDeUso _actualizarPersonaCompletaCasoDeUso;
    private readonly ConsultarPersonasCompletasCasoDeUso _consultarPersonasCompletasCasoDeUso;

    public PersonasControlador(
        ILogger<PersonasControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        GuardarPersonaCompletaCasoDeUso guardarPersonaCompletaCasoDeUso,
        ActualizarPersonaCompletaCasoDeUso actualizarPersonaCompletaCasoDeUso,
        ConsultarPersonasCompletasCasoDeUso consultarPersonasCompletasCasoDeUso)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _guardarPersonaCompletaCasoDeUso = guardarPersonaCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(guardarPersonaCompletaCasoDeUso));
        _actualizarPersonaCompletaCasoDeUso = actualizarPersonaCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarPersonaCompletaCasoDeUso));
        _consultarPersonasCompletasCasoDeUso = consultarPersonasCompletasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarPersonasCompletasCasoDeUso));
    }

    /// <summary>
    /// Crea una persona completa con todas sus relaciones
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<GuardarPersonaCompletaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearPersonaCompleta(
        [FromBody] GuardarPersonaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de persona completa", new Dictionary<string, string>
            {
                { "Accion", "CrearPersonaCompleta" }
            });

            // Obtener del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001"); // Valor por defecto para desarrollo
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _guardarPersonaCompletaCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al guardar persona completa", resultado.Errores);
            }

            // Para POST, siempre retornar 201 Created
            return this.Created(resultado.Valor, "Persona completa creada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorizaci?n al guardar persona completa", ex);
            _logger.LogWarning(ex, "Error de autorizaci?n: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorizaci?n", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al guardar persona completa", ex);
            _logger.LogError(ex, "Error al guardar persona completa: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al guardar persona completa");
        }
    }

    /// <summary>
    /// Actualiza una persona completa con actualización parcial
    /// Solo se actualizan los campos que vengan en el request (no null)
    /// Los campos que no vengan se mantienen como están en la base de datos
    /// </summary>
    [HttpPut("{idPersona}")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarPersonaCompletaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarPersonaCompleta(
        Guid idPersona,
        [FromBody] ActualizarPersonaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Actualización parcial de persona completa", new Dictionary<string, string>
            {
                { "Accion", "ActualizarPersonaCompleta" },
                { "IdPersonas", idPersona.ToString() }
            });

            // Validar que IdPersonas del request coincida con el de la ruta
            if (request.IdPersonas != idPersona)
            {
                return this.BadRequest("El IdPersonas de la ruta no coincide con el del body");
            }

            // Obtener del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001"); // Valor por defecto para desarrollo
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _actualizarPersonaCompletaCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al actualizar persona completa", resultado.Errores);
            }

            // Para PUT, siempre retornar 200 OK
            return this.Ok(resultado.Valor, "Persona completa actualizada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al actualizar persona completa", ex);
            _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar persona completa", ex);
            _logger.LogError(ex, "Error al actualizar persona completa: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar persona completa");
        }
    }

    /// <summary>
    /// Consulta personas completas con todas sus relaciones (cliente, contactos)
    /// Soporta búsqueda por IdPersonas, IdClientes y NumeroIdentificacion
    /// Los filtros se envían en el body (JSON) y la paginación en query parameters
    /// </summary>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<PersonaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<PersonaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarPersonas(
        [FromBody] ConsultarPersonasCompletasRequest? request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de personas completas", new Dictionary<string, string>
            {
                { "Accion", "ConsultarPersonas" },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() }
            });

            // Obtener IdCompania del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001"); // Valor por defecto para desarrollo

            // Si el request es null o no tiene IdCompania válido, crear/actualizar uno con el IdCompania del token
            if (request == null)
            {
                request = new ConsultarPersonasCompletasRequest(
                    IdCompania: idCompania);
            }
            else if (request.IdCompania == Guid.Empty)
            {
                // Si el request viene pero sin IdCompania válido, usar el del token manteniendo los demás filtros
                request = new ConsultarPersonasCompletasRequest(
                    IdCompania: idCompania,
                    IdPersonas: request.IdPersonas,
                    IdClientes: request.IdClientes,
                    NumeroIdentificacion: request.NumeroIdentificacion,
                    Nombres: request.Nombres,
                    Apellidos: request.Apellidos,
                    IdCatTipoIdentificacion: request.IdCatTipoIdentificacion,
                    IdCatProvincia: request.IdCatProvincia,
                    IdCatCiudad: request.IdCatCiudad);
            }

            var respuestaRepositorio = await _consultarPersonasCompletasCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta completada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorizaci?n al consultar personas completas", ex);
            _logger.LogWarning(ex, "Error de autorizaci?n: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorizaci?n", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar personas completas", ex);
            _logger.LogError(ex, "Error al consultar personas completas: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar personas completas");
        }
    }
}
