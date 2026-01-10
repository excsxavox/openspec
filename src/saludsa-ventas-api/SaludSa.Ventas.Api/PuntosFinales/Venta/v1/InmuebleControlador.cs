using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para gestión CRUD de inmuebles
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/ventas/{idVentas}/inmuebles")]
[Produces("application/json")]
public class InmuebleControlador : ControllerBase
{
    private readonly ILogger<InmuebleControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly ConsultarInmueblesCasoDeUso _consultarCasoDeUso;
    private readonly ObtenerInmuebleCasoDeUso _obtenerCasoDeUso;
    private readonly CrearInmuebleCasoDeUso _crearCasoDeUso;
    private readonly ActualizarInmuebleCasoDeUso _actualizarCasoDeUso;
    private readonly EliminarInmuebleCasoDeUso _eliminarCasoDeUso;

    public InmuebleControlador(
        ILogger<InmuebleControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ConsultarInmueblesCasoDeUso consultarCasoDeUso,
        ObtenerInmuebleCasoDeUso obtenerCasoDeUso,
        CrearInmuebleCasoDeUso crearCasoDeUso,
        ActualizarInmuebleCasoDeUso actualizarCasoDeUso,
        EliminarInmuebleCasoDeUso eliminarCasoDeUso)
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
    /// Consulta inmuebles con filtros opcionales y paginación opcional
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<InmuebleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<InmuebleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarInmuebles(
        int idVentas,
        [FromQuery] ConsultarInmueblesRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de inmuebles", new Dictionary<string, string>
            {
                { "Accion", "ConsultarInmuebles" },
                { "IdVentas", idVentas.ToString() },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() }
            });

            // Establecer IdVentas del request desde la ruta
            var requestConVenta = request with { IdVentas = idVentas };

            var respuestaRepositorio = await _consultarCasoDeUso.EjecutarAsync(
                requestConVenta,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta completada exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar inmuebles", ex);
            _logger.LogError(ex, "Error al consultar inmuebles: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar inmuebles");
        }
    }

    /// <summary>
    /// Obtiene un inmueble por su ID
    /// </summary>
    [HttpGet("{idInmuebles}")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerInmuebleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerInmueble(
        int idVentas,
        Guid idInmuebles,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerInmuebleRequest(IdInmuebles: idInmuebles);
            var resultado = await _obtenerCasoDeUso.EjecutarAsync(request, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.NotFound("Inmueble no encontrado", resultado.Errores);
            }

            // Validar que el inmueble pertenezca a la venta
            if (resultado.Valor.Inmueble.IdVentas != idVentas)
            {
                return this.NotFound("Inmueble no encontrado para la venta especificada");
            }

            return this.Ok(resultado.Valor, "Inmueble obtenido exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener inmueble", ex);
            _logger.LogError(ex, "Error al obtener inmueble: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener inmueble");
        }
    }

    /// <summary>
    /// Crea un nuevo inmueble
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<CrearInmuebleResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearInmueble(
        int idVentas,
        [FromBody] CrearInmuebleRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.IdVentas != idVentas)
            {
                return this.BadRequest("El ID de la venta en la ruta no coincide con el del body");
            }

            _loggerEventGrid.Info("Creación de inmueble", new Dictionary<string, string>
            {
                { "Accion", "CrearInmueble" },
                { "IdVentas", idVentas.ToString() }
            });

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _crearCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al crear inmueble", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Inmueble creado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear inmueble", ex);
            _logger.LogError(ex, "Error al crear inmueble: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al crear inmueble");
        }
    }

    /// <summary>
    /// Actualiza un inmueble existente
    /// </summary>
    [HttpPut("{idInmuebles}")]
    [ProducesResponseType(typeof(RespuestaApi<ActualizarInmuebleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarInmueble(
        int idVentas,
        Guid idInmuebles,
        [FromBody] ActualizarInmuebleRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.IdInmuebles != idInmuebles)
            {
                return this.BadRequest("El ID del inmueble en la ruta no coincide con el del body");
            }

            if (request.IdVentas != idVentas)
            {
                return this.BadRequest("El ID de la venta en la ruta no coincide con el del body");
            }

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _actualizarCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Inmueble no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al actualizar inmueble", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Inmueble actualizado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar inmueble", ex);
            _logger.LogError(ex, "Error al actualizar inmueble: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar inmueble");
        }
    }

    /// <summary>
    /// Elimina (soft delete) un inmueble
    /// </summary>
    [HttpDelete("{idInmuebles}")]
    [ProducesResponseType(typeof(RespuestaApi<EliminarInmuebleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EliminarInmueble(
        int idVentas,
        Guid idInmuebles,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new EliminarInmuebleRequest(IdInmuebles: idInmuebles);

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _eliminarCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Inmueble no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al eliminar inmueble", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Inmueble eliminado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al eliminar inmueble", ex);
            _logger.LogError(ex, "Error al eliminar inmueble: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al eliminar inmueble");
        }
    }
}
