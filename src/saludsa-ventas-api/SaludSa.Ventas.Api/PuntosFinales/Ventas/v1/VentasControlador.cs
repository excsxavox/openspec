using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Infraestructura.CasosDeUso;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Api.PuntosFinales.Ventas.v1;

/// <summary>
/// Controlador para la gestión de ventas
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasControlador : ControllerBase
{
    private readonly ILogger<VentasControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly ICambiarEstadoVentaCasoDeUso _cambiarEstadoCasoDeUso;
    private readonly IConsultarVentasPendientesCasoDeUso _consultarPendientesCasoDeUso;
    private readonly IReabrirVentaPendienteCasoDeUso _reabrirVentaCasoDeUso;
    private readonly IConsultarVentasRealizadasCasoDeUso _consultarRealizadasCasoDeUso;
    private readonly GuardarVentaCompletaCasoDeUso _guardarVentaCompletaCasoDeUso;
    private readonly ConsultarVentasCompletasCasoDeUso _consultarVentasCompletasCasoDeUso;

    public VentasControlador(
        ILogger<VentasControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ICambiarEstadoVentaCasoDeUso cambiarEstadoCasoDeUso,
        IConsultarVentasPendientesCasoDeUso consultarPendientesCasoDeUso,
        IReabrirVentaPendienteCasoDeUso reabrirVentaCasoDeUso,
        IConsultarVentasRealizadasCasoDeUso consultarRealizadasCasoDeUso,
        GuardarVentaCompletaCasoDeUso guardarVentaCompletaCasoDeUso,
        ConsultarVentasCompletasCasoDeUso consultarVentasCompletasCasoDeUso)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _cambiarEstadoCasoDeUso = cambiarEstadoCasoDeUso ?? throw new ArgumentNullException(nameof(cambiarEstadoCasoDeUso));
        _consultarPendientesCasoDeUso = consultarPendientesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarPendientesCasoDeUso));
        _reabrirVentaCasoDeUso = reabrirVentaCasoDeUso ?? throw new ArgumentNullException(nameof(reabrirVentaCasoDeUso));
        _consultarRealizadasCasoDeUso = consultarRealizadasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarRealizadasCasoDeUso));
        _guardarVentaCompletaCasoDeUso = guardarVentaCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(guardarVentaCompletaCasoDeUso));
        _consultarVentasCompletasCasoDeUso = consultarVentasCompletasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCompletasCasoDeUso));
    }

    /// <summary>
    /// Cambia el estado de una venta
    /// Estados válidos: 0=Eliminada, 1=Pendiente, 2=EnProceso, 3=Aprobada, 4=Rechazada, 5=Completada, 6=Cancelada
    /// </summary>
    /// <param name="ventaId">ID de la venta</param>
    /// <param name="request">Datos para cambiar el estado</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con el nuevo estado de la venta</returns>
    [HttpPut("{ventaId}/estado")]
    [ProducesResponseType(typeof(CambiarEstadoVentaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        Guid ventaId,
        [FromBody] CambiarEstadoVentaRequest request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Cambio de estado solicitado para VentaId {VentaId} a {Estado} por Usuario {UsuarioId}",
            ventaId,
            request.NuevoEstado,
            request.UsuarioId);

        // Validar que el VentaId del request coincida con el de la ruta
        if (request.VentaId != ventaId)
        {
            return BadRequest(new
            {
                error = "El VentaId del body no coincide con el de la ruta",
                ventaIdRuta = ventaId,
                ventaIdBody = request.VentaId
            });
        }

        var resultado = await _cambiarEstadoCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            _logger.LogWarning(
                "Error al cambiar estado de venta {VentaId}: {Errores}",
                ventaId,
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation(
            "Estado de venta {VentaId} cambiado exitosamente a {Estado}",
            ventaId,
            resultado.Valor?.EstadoActual);

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Consulta las ventas pendientes de un usuario
    /// </summary>
    /// <param name="usuarioId">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas pendientes</returns>
    [HttpGet("pendientes")]
    [ProducesResponseType(typeof(ConsultarVentasPendientesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConsultarPendientes(
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Consultando ventas pendientes para usuario {UsuarioId}", usuarioId);

        var request = new ConsultarVentasPendientesRequest
        {
            UsuarioId = usuarioId
        };

        var resultado = await _consultarPendientesCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            _logger.LogWarning(
                "Error al consultar ventas pendientes para usuario {UsuarioId}: {Errores}",
                usuarioId,
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation(
            "Se encontraron {Cantidad} ventas pendientes para usuario {UsuarioId}",
            resultado.Valor?.Ventas?.Count ?? 0,
            usuarioId);

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Reabre una venta pendiente que fue cerrada
    /// </summary>
    /// <param name="ventaId">ID de la venta a reabrir</param>
    /// <param name="usuarioId">ID del usuario que realiza la acción</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado de la operación</returns>
    [HttpPut("{ventaId}/reabrir")]
    [ProducesResponseType(typeof(ReabrirVentaPendienteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reabrir(
        Guid ventaId,
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Reapertura de venta {VentaId} solicitada por usuario {UsuarioId}",
            ventaId,
            usuarioId);

        var request = new ReabrirVentaPendienteRequest
        {
            VentaId = ventaId,
            UsuarioId = usuarioId
        };

        var resultado = await _reabrirVentaCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            _logger.LogWarning(
                "Error al reabrir venta {VentaId}: {Errores}",
                ventaId,
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation("Venta {VentaId} reabierta exitosamente", ventaId);

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Consulta las ventas realizadas (completadas) de un usuario
    /// </summary>
    /// <param name="usuarioId">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas realizadas</returns>
    [HttpGet("realizadas")]
    [ProducesResponseType(typeof(ConsultarVentasRealizadasResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConsultarRealizadas(
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Consultando ventas realizadas para usuario {UsuarioId}", usuarioId);

        var request = new ConsultarVentasRealizadasRequest
        {
            UsuarioId = usuarioId
        };

        var resultado = await _consultarRealizadasCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            _logger.LogWarning(
                "Error al consultar ventas realizadas para usuario {UsuarioId}: {Errores}",
                usuarioId,
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation(
            "Se encontraron {Cantidad} ventas realizadas para usuario {UsuarioId}",
            resultado.Valor?.Ventas?.Count ?? 0,
            usuarioId);

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Crea una venta completa con todas sus relaciones
    /// </summary>
    [HttpPost("ventas")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearVentaCompleta(
        [FromBody] GuardarVentaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de venta completa", new Dictionary<string, string>
            {
                { "Accion", "CrearVentaCompleta" }
            });

            // Obtener del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001"); // Valor por defecto para desarrollo
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _guardarVentaCompletaCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al guardar venta completa", resultado.Errores);
            }

            // Para POST, siempre retornar 201 Created
            return this.Created(resultado.Valor, "Venta completa creada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al guardar venta completa", ex);
            _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al guardar venta completa", ex);
            _logger.LogError(ex, "Error al guardar venta completa: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al guardar venta completa");
        }
    }

    /// <summary>
    /// Actualiza una venta completa con todas sus relaciones
    /// </summary>
    [HttpPut("ventas/{idVenta}")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarVentaCompleta(
        Guid idVenta,
        [FromBody] GuardarVentaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Actualización de venta completa", new Dictionary<string, string>
            {
                { "Accion", "ActualizarVentaCompleta" },
                { "IdVentas", idVenta.ToString() }
            });

            // Validar que IdVentas esté presente en el request
            if (!request.IdVentas.HasValue || request.IdVentas.Value == Guid.Empty)
            {
                return this.BadRequest("El IdVentas es requerido en el body para actualizar una venta");
            }

            // Validar que el IdVentas de la ruta coincida con el del body
            if (request.IdVentas.Value != idVenta)
            {
                return this.BadRequest("El IdVentas de la ruta no coincide con el del body");
            }

            // Obtener del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001"); // Valor por defecto para desarrollo
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _guardarVentaCompletaCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al actualizar venta completa", resultado.Errores);
            }

            // Para PUT, siempre retornar 200 OK
            return this.Ok(resultado.Valor, "Venta completa actualizada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al actualizar venta completa", ex);
            _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar venta completa", ex);
            _logger.LogError(ex, "Error al actualizar venta completa: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar venta completa");
        }
    }

    /// <summary>
    /// Consulta ventas completas con todas sus relaciones (metodosPago, documentos, inmueble)
    /// Los filtros se envían en el body (JSON) y la paginación en query parameters
    /// </summary>
    [HttpGet("ventas")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<VentaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<VentaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentasCompletas(
        [FromBody] ConsultarVentasCompletasRequest? request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de ventas completas", new Dictionary<string, string>
            {
                { "Accion", "ConsultarVentasCompletas" },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() }
            });

            // Obtener IdCompania del token JWT (temporalmente permite valor por defecto en desarrollo)
            var idCompania = User.ObtenerIdCompania() 
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001"); // Valor por defecto para desarrollo

            // Si el request es null o no tiene IdCompania válido, crear/actualizar uno con el IdCompania del token
            if (request == null)
            {
                request = new ConsultarVentasCompletasRequest(
                    IdCompania: idCompania);
            }
            else if (request.IdCompania == Guid.Empty)
            {
                // Si el request viene pero sin IdCompania válido, usar el del token manteniendo los demás filtros
                request = new ConsultarVentasCompletasRequest(
                    IdCompania: idCompania,
                    IdVentas: request.IdVentas,
                    IdPersona: request.IdPersona,
                    IdClienteTipoContratante: request.IdClienteTipoContratante,
                    IdClienteTipoTitular: request.IdClienteTipoTitular,
                    IdCatEtapa: request.IdCatEtapa,
                    IdCatEstado: request.IdCatEstado,
                    IdCatTipoVenta: request.IdCatTipoVenta,
                    IdVendedor: request.IdVendedor,
                    IdGrupoProducto: request.IdGrupoProducto,
                    IdProducto: request.IdProducto,
                    IdPlan: request.IdPlan,
                    MontoMinimo: request.MontoMinimo,
                    MontoMaximo: request.MontoMaximo,
                    FechaCreacionDesde: request.FechaCreacionDesde,
                    FechaCreacionHasta: request.FechaCreacionHasta,
                    IdCatTipoMetodoPago: request.IdCatTipoMetodoPago,
                    IdCatTipoDocumento: request.IdCatTipoDocumento,
                    IdCatEstadoDocumento: request.IdCatEstadoDocumento,
                    NumeroCertificado: request.NumeroCertificado,
                    IdGeneradoPorUsuario: request.IdGeneradoPorUsuario,
                    FechaGeneracionDesde: request.FechaGeneracionDesde,
                    FechaGeneracionHasta: request.FechaGeneracionHasta,
                    IdCatTipoBien: request.IdCatTipoBien,
                    IdCatProvincia: request.IdCatProvincia,
                    IdCatCiudad: request.IdCatCiudad,
                    Sector: request.Sector,
                    CumpleValidaciones: request.CumpleValidaciones);
            }

            var respuestaRepositorio = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta completada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("Error de autorización al consultar ventas completas", ex);
            _logger.LogWarning(ex, "Error de autorización: {Mensaje}", ex.Message);
            return this.BadRequest("Error de autorización", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas completas", ex);
            _logger.LogError(ex, "Error al consultar ventas completas: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar ventas completas");
        }
    }
}
