using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;

namespace SaludSa.Requerimientos.Api.PuntosFinales.Requerimientos.v1;

/// <summary>
/// Controlador para operaciones relacionadas con requerimientos de atención al cliente
/// </summary>
[ApiController]
[Route("api/requerimientos/v1")]
[Produces("application/json")]
public class RequerimientosControlador : ControllerBase
{
    private readonly CrearSolicitudCasoDeUso _crearSolicitudCasoDeUso;
    private readonly ILogger<RequerimientosControlador> _logger;

    public RequerimientosControlador(
        CrearSolicitudCasoDeUso crearSolicitudCasoDeUso,
        ILogger<RequerimientosControlador> logger)
    {
        _crearSolicitudCasoDeUso = crearSolicitudCasoDeUso ?? throw new ArgumentNullException(nameof(crearSolicitudCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Crea un nuevo requerimiento de atención al cliente con sus teléfonos de contacto relacionados.
    /// </summary>
    /// <param name="solicitud">Datos del requerimiento a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Requerimiento creado con información básica</returns>
    /// <response code="201">Requerimiento creado exitosamente</response>
    /// <response code="400">Error de validación (datos inválidos, teléfonos faltantes, etc.)</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("requerimientos")]
    [ProducesResponseType(typeof(RespuestaApi<SolicitudCreadaDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearRequerimiento(
        [FromBody] CrearSolicitudSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener usuario desde token JWT
            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _crearSolicitudCasoDeUso.EjecutarAsync(
                solicitud,
                usuarioAuditoria,
                cancellationToken);

            var respuesta = new RespuestaApi<SolicitudCreadaDto>(resultado, 201, "Requerimiento creado exitosamente");
            return CreatedAtAction(
                nameof(CrearRequerimiento),
                new { idSolicitud = resultado.IdSolicitud },
                respuesta);
        }
        catch (ValidacionDominioExcepcion ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error de validación al crear requerimiento: {Mensaje}", mensaje);
            }
            return this.BadRequest("Error de validación", mensaje);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear requerimiento: {Mensaje}", mensaje);
            }
            return this.ErrorDesdeExcepcion(ex, "Error al crear el requerimiento");
        }
    }
}
