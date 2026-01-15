using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.ZonificacionVenta.v1;

/// <summary>
/// Controlador para la gestión de zonificaciones de venta
/// Permite asignar lugares (zonas) a usuarios para la gestión de ventas
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/zonificaciones-venta")]
[Produces("application/json")]
[Tags("Zonificación de Venta")]
public class ZonificacionVentaControlador : ControllerBase
{
    private readonly ILogger<ZonificacionVentaControlador> _logger;
    private readonly ConsultarZonificacionVentaCasoDeUso _consultarCasoDeUso;
    private readonly ObtenerZonificacionVentaCasoDeUso _obtenerCasoDeUso;
    private readonly CrearZonificacionVentaCasoDeUso _crearCasoDeUso;
    private readonly ActualizarZonificacionVentaCasoDeUso _actualizarCasoDeUso;
    private readonly EliminarZonificacionVentaCasoDeUso _eliminarCasoDeUso;
    private readonly ObtenerZonificacionesPorUsuarioCasoDeUso _obtenerPorUsuarioCasoDeUso;

    public ZonificacionVentaControlador(
        ILogger<ZonificacionVentaControlador> logger,
        ConsultarZonificacionVentaCasoDeUso consultarCasoDeUso,
        ObtenerZonificacionVentaCasoDeUso obtenerCasoDeUso,
        CrearZonificacionVentaCasoDeUso crearCasoDeUso,
        ActualizarZonificacionVentaCasoDeUso actualizarCasoDeUso,
        EliminarZonificacionVentaCasoDeUso eliminarCasoDeUso,
        ObtenerZonificacionesPorUsuarioCasoDeUso obtenerPorUsuarioCasoDeUso)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
        _obtenerCasoDeUso = obtenerCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerCasoDeUso));
        _crearCasoDeUso = crearCasoDeUso ?? throw new ArgumentNullException(nameof(crearCasoDeUso));
        _actualizarCasoDeUso = actualizarCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarCasoDeUso));
        _eliminarCasoDeUso = eliminarCasoDeUso ?? throw new ArgumentNullException(nameof(eliminarCasoDeUso));
        _obtenerPorUsuarioCasoDeUso = obtenerPorUsuarioCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerPorUsuarioCasoDeUso));
    }

    /// <summary>
    /// Consulta zonificaciones de venta con filtros y paginación opcional
    /// </summary>
    /// <param name="request">Filtros de consulta</param>
    /// <param name="pagina">Número de página (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de zonificaciones de venta</returns>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<List<ZonificacionVentaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Consultar(
        [FromBody] ConsultarZonificacionVentaRequest? request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando zonificaciones de venta");

            var idCompania = User.ObtenerIdCompania()
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001");

            request ??= new ConsultarZonificacionVentaRequest();

            if (!request.IdCompania.HasValue || request.IdCompania == Guid.Empty)
            {
                request = request with { IdCompania = idCompania };
            }

            var resultado = await _consultarCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al consultar zonificaciones", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Consulta completada exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar zonificaciones de venta: {Mensaje}", ex.Message);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al consultar zonificaciones");
        }
    }

    /// <summary>
    /// Obtiene una zonificación de venta por su ID
    /// </summary>
    /// <param name="id">ID de la zonificación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Zonificación de venta</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RespuestaApi<ZonificacionVentaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPorId(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo zonificación de venta {Id}", id);

            var resultado = await _obtenerCasoDeUso.EjecutarAsync(id, cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Zonificación no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al obtener zonificación", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Zonificación obtenida exitosamente");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener zonificación {Id}: {Mensaje}", id, ex.Message);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al obtener zonificación");
        }
    }

    /// <summary>
    /// Obtiene las zonificaciones asignadas a un usuario
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="soloUltima">Si es true, devuelve solo la zonificación más reciente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de zonificaciones del usuario</returns>
    [HttpGet("usuario/{idUsuario:guid}")]
    [ProducesResponseType(typeof(RespuestaApi<List<ZonificacionVentaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPorUsuario(
        Guid idUsuario,
        [FromQuery] bool soloUltima = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo zonificaciones para usuario {IdUsuario}, soloUltima: {SoloUltima}", idUsuario, soloUltima);

            var idCompania = User.ObtenerIdCompania()
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001");

            var resultado = await _obtenerPorUsuarioCasoDeUso.EjecutarAsync(
                idUsuario,
                idCompania,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al obtener zonificaciones del usuario", resultado.Errores);
            }

            var zonificaciones = resultado.Valor ?? new List<ZonificacionVentaDto>();

            // Si soloUltima es true, devolver solo la más reciente
            if (soloUltima && zonificaciones.Count > 0)
            {
                var ultimaZonificacion = zonificaciones
                    .Where(z => z.Activo)
                    .OrderByDescending(z => z.FechaCreacion)
                    .FirstOrDefault();

                if (ultimaZonificacion != null)
                {
                    return this.Ok(new List<ZonificacionVentaDto> { ultimaZonificacion }, "Zonificación más reciente obtenida");
                }
                return this.Ok(new List<ZonificacionVentaDto>(), "No hay zonificaciones activas");
            }

            return this.Ok(zonificaciones, $"Se encontraron {zonificaciones.Count} zonificaciones");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener zonificaciones para usuario {IdUsuario}: {Mensaje}", idUsuario, ex.Message);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al obtener zonificaciones del usuario");
        }
    }

    /// <summary>
    /// Crea una nueva zonificación de venta
    /// </summary>
    /// <param name="request">Datos de la zonificación a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Zonificación creada</returns>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<CrearZonificacionVentaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Crear(
        [FromBody] CrearZonificacionVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Creando zonificación de venta para Usuario {IdUsuario} en Lugar {IdLugar}",
                request.IdUsuario,
                request.IdLugar);

            var idCompania = User.ObtenerIdCompania()
                ?? Guid.Parse("00000000-0000-0000-0000-000000000001");
            var usuarioCreacion = User.Identity?.Name ?? "sistema";

            var resultado = await _crearCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                usuarioCreacion,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al crear zonificación", resultado.Errores);
            }

            return this.Created(resultado.Valor, resultado.Valor!.Mensaje);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear zonificación de venta: {Mensaje}", ex.Message);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al crear zonificación");
        }
    }

    /// <summary>
    /// Actualiza una zonificación de venta existente (actualización parcial)
    /// </summary>
    /// <param name="id">ID de la zonificación a actualizar</param>
    /// <param name="request">Datos a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Zonificación actualizada</returns>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(RespuestaApi<ActualizarZonificacionVentaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Actualizar(
        Guid id,
        [FromBody] ActualizarZonificacionVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Actualizando zonificación de venta {Id}", id);

            var usuarioModificacion = User.Identity?.Name ?? "sistema";

            var resultado = await _actualizarCasoDeUso.EjecutarAsync(
                id,
                request,
                usuarioModificacion,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Zonificación no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al actualizar zonificación", resultado.Errores);
            }

            return this.Ok(resultado.Valor, resultado.Valor!.Mensaje);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar zonificación {Id}: {Mensaje}", id, ex.Message);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar zonificación");
        }
    }

    /// <summary>
    /// Elimina (lógicamente) una zonificación de venta
    /// </summary>
    /// <param name="id">ID de la zonificación a eliminar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado de la eliminación</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(RespuestaApi<EliminarZonificacionVentaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Eliminar(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Eliminando zonificación de venta {Id}", id);

            var usuarioEliminacion = User.Identity?.Name ?? "sistema";

            var resultado = await _eliminarCasoDeUso.EjecutarAsync(
                id,
                usuarioEliminacion,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Zonificación no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al eliminar zonificación", resultado.Errores);
            }

            return this.Ok(resultado.Valor, resultado.Valor!.Mensaje);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al eliminar zonificación {Id}: {Mensaje}", id, ex.Message);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al eliminar zonificación");
        }
    }
}
