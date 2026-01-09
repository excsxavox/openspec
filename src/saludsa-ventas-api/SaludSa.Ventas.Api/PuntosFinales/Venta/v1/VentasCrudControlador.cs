using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para gestión CRUD de ventas
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/ventas")]
[Produces("application/json")]
public class VentasCrudControlador : ControllerBase
{
    private readonly ILogger<VentasCrudControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly ConsultarVentasCasoDeUso _consultarCasoDeUso;
    private readonly ObtenerVentaCasoDeUso _obtenerCasoDeUso;
    private readonly CrearVentaCasoDeUso _crearCasoDeUso;
    private readonly ActualizarVentaCasoDeUso _actualizarCasoDeUso;
    private readonly EliminarVentaCasoDeUso _eliminarCasoDeUso;

    public VentasCrudControlador(
        ILogger<VentasCrudControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ConsultarVentasCasoDeUso consultarCasoDeUso,
        ObtenerVentaCasoDeUso obtenerCasoDeUso,
        CrearVentaCasoDeUso crearCasoDeUso,
        ActualizarVentaCasoDeUso actualizarCasoDeUso,
        EliminarVentaCasoDeUso eliminarCasoDeUso)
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
    /// Consulta ventas con filtros opcionales y paginación opcional
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<VentaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<VentaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentas(
        [FromQuery] ConsultarVentasRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de ventas", new Dictionary<string, string>
            {
                { "Accion", "ConsultarVentas" },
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
            _loggerEventGrid.Error("Error de autorización al consultar ventas", ex);
            _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas", ex);
            _logger.LogError(ex, "Error al consultar ventas: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar ventas");
        }
    }

    /// <summary>
    /// Obtiene una venta por su ID
    /// </summary>
    [HttpGet("{idVentas}")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerVentaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerVenta(
        int idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerVentaRequest(IdVentas: idVentas);
            var resultado = await _obtenerCasoDeUso.EjecutarAsync(request, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.NotFound("Venta no encontrada", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Venta obtenida exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener venta", ex);
            _logger.LogError(ex, "Error al obtener venta: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener venta");
        }
    }

    /// <summary>
    /// Crea una nueva venta
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<CrearVentaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearVenta(
        [FromBody] CrearVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de venta", new Dictionary<string, string>
            {
                { "Accion", "CrearVenta" },
                { "IdClienteTipoContratante", request.IdClienteTipoContratante.ToString() }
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
                return this.BadRequest("Error al crear venta", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Venta creada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al crear venta", ex);
            _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear venta", ex);
            _logger.LogError(ex, "Error al crear venta: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al crear venta");
        }
    }

    /// <summary>
    /// Actualiza una venta existente
    /// </summary>
    [HttpPut("{idVentas}")]
    [ProducesResponseType(typeof(RespuestaApi<ActualizarVentaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarVenta(
        int idVentas,
        [FromBody] ActualizarVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.IdVentas != idVentas)
            {
                return this.BadRequest("El ID de la ruta no coincide con el del body");
            }

            // Obtener del token JWT
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _actualizarCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Venta no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al actualizar venta", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Venta actualizada exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar venta", ex);
            _logger.LogError(ex, "Error al actualizar venta: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar venta");
        }
    }

    /// <summary>
    /// Elimina (soft delete) una venta
    /// </summary>
    [HttpDelete("{idVentas}")]
    [ProducesResponseType(typeof(RespuestaApi<EliminarVentaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EliminarVenta(
        int idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new EliminarVentaRequest(IdVentas: idVentas);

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
                    return this.NotFound("Venta no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al eliminar venta", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Venta eliminada exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al eliminar venta", ex);
            _logger.LogError(ex, "Error al eliminar venta: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al eliminar venta");
        }
    }
}
