using Microsoft.AspNetCore.Mvc;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Api.PuntosFinales.Affinity.v1;

/// <summary>
/// Controlador que expone endpoints específicos para interactuar con Affinity API.
/// Centraliza la lógica de autenticación y construcción de URLs de Affinity.
/// </summary>
[ApiController]
[Route("api/conexion-externa/v1/affinity")]
[Produces("application/json")]
public class AffinityControlador : ControllerBase
{
    private readonly IObtenerDependientesAffinityCasoDeUso _obtenerDependientesCasoDeUso;
    private readonly IObtenerPagosInstalmentosAffinityCasoDeUso _obtenerPagosInstalmentosCasoDeUso;

    /// <summary>
    /// Inicializa el controlador con los casos de uso de Affinity.
    /// </summary>
    /// <param name="obtenerDependientesCasoDeUso">Caso de uso para obtener dependientes.</param>
    /// <param name="obtenerPagosInstalmentosCasoDeUso">Caso de uso para obtener pagos e instalmentos.</param>
    public AffinityControlador(
        IObtenerDependientesAffinityCasoDeUso obtenerDependientesCasoDeUso,
        IObtenerPagosInstalmentosAffinityCasoDeUso obtenerPagosInstalmentosCasoDeUso)
    {
        _obtenerDependientesCasoDeUso = obtenerDependientesCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerDependientesCasoDeUso));
        _obtenerPagosInstalmentosCasoDeUso = obtenerPagosInstalmentosCasoDeUso ??
            throw new ArgumentNullException(nameof(obtenerPagosInstalmentosCasoDeUso));
    }

    /// <summary>
    /// Obtiene los dependientes de un contrato desde Affinity API.
    /// </summary>
    /// <param name="numeroCertificado">Número de certificado del documento.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de dependientes o lista vacía si no hay dependientes o hay error.</returns>
    /// <response code="200">Lista de dependientes obtenida exitosamente (puede estar vacía).</response>
    /// <response code="400">Número de certificado inválido.</response>
    /// <response code="500">Error interno del servidor.</response>
    [HttpGet("dependientes/{numeroCertificado}")]
    [ProducesResponseType(typeof(List<DependienteAffinityDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerDependientes(
        [FromRoute] string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroCertificado))
        {
            return BadRequest(new { Mensaje = "El número de certificado es requerido." });
        }

        try
        {
            var dependientes = await _obtenerDependientesCasoDeUso.EjecutarAsync(
                numeroCertificado,
                cancellationToken);

            // Los DTOs tienen la misma estructura, así que se pueden retornar directamente
            // El deserializador JSON manejará correctamente los nombres de propiedades
            return Ok(dependientes);
        }
        catch (Exception ex)
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { Mensaje = "Error al obtener dependientes desde Affinity.", Detalle = ex.Message });
        }
    }

    /// <summary>
    /// Obtiene los pagos e instalmentos de un contrato desde Affinity API.
    /// </summary>
    /// <param name="idContrato">ID del contrato (número de contrato).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Datos de pagos e instalmentos o null si hay error o no hay pagos.</returns>
    /// <response code="200">Datos de pagos e instalmentos obtenidos exitosamente (puede ser null si no hay pagos).</response>
    /// <response code="400">ID de contrato inválido.</response>
    /// <response code="500">Error interno del servidor.</response>
    [HttpGet("pagos-instalmentos/{idContrato}")]
    [ProducesResponseType(typeof(PagosInstalmentosAffinityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerPagosInstalmentos(
        [FromRoute] string idContrato,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idContrato))
        {
            return BadRequest(new { Mensaje = "El ID de contrato es requerido." });
        }

        try
        {
            var pagos = await _obtenerPagosInstalmentosCasoDeUso.EjecutarAsync(
                idContrato,
                cancellationToken);

            return Ok(pagos);
        }
        catch (Exception ex)
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { Mensaje = "Error al obtener pagos e instalmentos desde Affinity.", Detalle = ex.Message });
        }
    }
}
