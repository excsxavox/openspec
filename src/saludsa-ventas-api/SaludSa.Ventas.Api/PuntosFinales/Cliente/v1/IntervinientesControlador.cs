using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
using SaludSa.Ventas.Infraestructura.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Cliente.v1;

/// <summary>
/// Controlador para gestión orquestada de intervinientes completos (Interviniente + Cliente + Contactos)
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/intervinientes")]
[Produces("application/json")]
public class IntervinientesControlador : ControllerBase
{
    private readonly ILogger<IntervinientesControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly GuardarIntervinienteCompletaCasoDeUso _guardarIntervinienteCompletaCasoDeUso;
    private readonly ActualizarIntervinienteCompletaCasoDeUso _actualizarIntervinienteCompletaCasoDeUso;
    private readonly ConsultarIntervinientesCompletasCasoDeUso _consultarIntervinientesCompletasCasoDeUso;

    public IntervinientesControlador(
        ILogger<IntervinientesControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        GuardarIntervinienteCompletaCasoDeUso guardarIntervinienteCompletaCasoDeUso,
        ActualizarIntervinienteCompletaCasoDeUso actualizarIntervinienteCompletaCasoDeUso,
        ConsultarIntervinientesCompletasCasoDeUso consultarIntervinientesCompletasCasoDeUso)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _guardarIntervinienteCompletaCasoDeUso = guardarIntervinienteCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(guardarIntervinienteCompletaCasoDeUso));
        _actualizarIntervinienteCompletaCasoDeUso = actualizarIntervinienteCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarIntervinienteCompletaCasoDeUso));
        _consultarIntervinientesCompletasCasoDeUso = consultarIntervinientesCompletasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarIntervinientesCompletasCasoDeUso));
    }

    /// <summary>
    /// Crea un interviniente completo con todas sus relaciones
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<GuardarIntervinienteCompletaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearIntervinienteCompleto(
        [FromBody] GuardarIntervinienteCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de interviniente completo", new Dictionary<string, string>
            {
                { "Accion", "CrearIntervinienteCompleto" }
            });

            // Obtener del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001"); // Valor por defecto para desarrollo
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _guardarIntervinienteCompletaCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al guardar interviniente completo", resultado.Errores);
            }

            // Para POST, siempre retornar 201 Created
            return this.Created(resultado.Valor, "Interviniente completo creado exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al guardar interviniente completo", ex);
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            }
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al guardar interviniente completo", ex);
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al guardar interviniente completo: {Mensaje}", ex.Message);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al guardar interviniente completo");
        }
    }

    /// <summary>
    /// Actualiza un interviniente completo con actualización parcial
    /// Solo se actualizan los campos que vengan en el request (no null)
    /// Los campos que no vengan se mantienen como están en la base de datos
    /// </summary>
    [HttpPut("{idInterviniente}")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarIntervinienteCompletaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarIntervinienteCompleto(
        Guid idInterviniente,
        [FromBody] ActualizarIntervinienteCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Actualización parcial de interviniente completo", new Dictionary<string, string>
            {
                { "Accion", "ActualizarIntervinienteCompleto" },
                { "IdIntervinientes", idInterviniente.ToString() }
            });

            // Usar el IdIntervinientes de la ruta (no requiere que venga en el body)
            request.IdIntervinientes = idInterviniente;

            // Obtener del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001"); // Valor por defecto para desarrollo
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _actualizarIntervinienteCompletaCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al actualizar interviniente completo", resultado.Errores);
            }

            // Para PUT, siempre retornar 200 OK
            return this.Ok(resultado.Valor, "Interviniente completo actualizado exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al actualizar interviniente completo", ex);
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            }
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar interviniente completo", ex);
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar interviniente completo: {Mensaje}", ex.Message);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar interviniente completo");
        }
    }

    /// <summary>
    /// Consulta intervinientes completos con todas sus relaciones (cliente, contactos)
    /// Soporta búsqueda por IdIntervinientes, IdClientes y NumeroIdentificacion
    /// Los filtros se envían en el body (JSON) y la paginación en query parameters
    /// </summary>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<IntervinienteCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<IntervinienteCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarIntervinientes(
        [FromBody] ConsultarIntervinientesCompletasRequest? request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de intervinientes completos", new Dictionary<string, string>
            {
                { "Accion", "ConsultarIntervinientes" },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() }
            });

            // Obtener IdCompania del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001"); // Valor por defecto para desarrollo

            // Si el request es null o no tiene IdCompania válido, crear/actualizar uno con el IdCompania del token
            if (request == null)
            {
                request = new ConsultarIntervinientesCompletasRequest(
                    IdCompania: idCompania);
            }
            else if (request.IdCompania == Guid.Empty)
            {
                // Si el request viene pero sin IdCompania válido, usar el del token manteniendo los demás filtros
                request = new ConsultarIntervinientesCompletasRequest(
                    IdCompania: idCompania,
                    IdIntervinientes: request.IdIntervinientes,
                    IdClientes: request.IdClientes,
                    NumeroIdentificacion: request.NumeroIdentificacion,
                    Nombres: request.Nombres,
                    Apellidos: request.Apellidos,
                    IdCatTipoIdentificacion: request.IdCatTipoIdentificacion,
                    IdCatProvincia: request.IdCatProvincia,
                    IdCatCiudad: request.IdCatCiudad);
            }

            var respuestaRepositorio = await _consultarIntervinientesCompletasCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta completada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al consultar intervinientes completos", ex);
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            }
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar intervinientes completos", ex);
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar intervinientes completos: {Mensaje}", ex.Message);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al consultar intervinientes completos");
        }
    }
}
