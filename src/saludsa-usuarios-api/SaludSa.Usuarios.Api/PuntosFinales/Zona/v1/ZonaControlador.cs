using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales;

namespace SaludSa.Usuarios.Api.PuntosFinales.Zona.v1;

/// <summary>
/// Controlador para gestión de zonas jerárquicas
/// </summary>
[ApiController]
[Route("api/zonas/v1")]
[Produces("application/json")]
[Authorize]
public class ZonaControlador : JerarquiaControladorBase<ZonaControlador>
{
    private readonly IObtenerJerarquiaZonasCasoDeUso _obtenerJerarquiaZonasCasoDeUso;
    private readonly IObtenerZonaPorIdCasoDeUso _obtenerZonaPorIdCasoDeUso;

    /// <summary>
    /// Constructor del controlador de zonas
    /// </summary>
    /// <param name="obtenerJerarquiaZonasCasoDeUso">Caso de uso para obtener jerarquía de zonas</param>
    /// <param name="obtenerZonaPorIdCasoDeUso">Caso de uso para obtener zona por ID</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ZonaControlador(
        IObtenerJerarquiaZonasCasoDeUso obtenerJerarquiaZonasCasoDeUso,
        IObtenerZonaPorIdCasoDeUso obtenerZonaPorIdCasoDeUso,
        ILoggerPort loggerEventGrid)
        : base(loggerEventGrid)
    {
        _obtenerJerarquiaZonasCasoDeUso = obtenerJerarquiaZonasCasoDeUso;
        _obtenerZonaPorIdCasoDeUso = obtenerZonaPorIdCasoDeUso;
    }

    /// <summary>
    /// Obtiene todas las zonas jerárquicas de una compañía usando el patrón Composite
    /// </summary>
    /// <remarks>
    /// Si no se proporciona idCompania, se obtiene del token JWT.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="idCompania">ID de la compañía (opcional, se toma del token si no se proporciona)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Jerarquía completa de zonas de la compañía</returns>
    /// <response code="200">Jerarquía de zonas obtenida exitosamente</response>
    /// <response code="400">Error de validación (idCompania inválido o no encontrado en token)</response>
    /// <response code="404">No se encontraron zonas para la compañía</response>
    [HttpGet("compania/{idCompania?}")]
    [ProducesResponseType(typeof(RespuestaApi<JerarquiaZonasRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> ObtenerJerarquiaZonas(
        [FromRoute] Guid? idCompania = null,
        CancellationToken cancellationToken = default)
    {
        return ObtenerJerarquiaAsync(
            idCompania: idCompania,
            accion: "ObtenerJerarquiaZonas",
            mensajeSolicitud: "Solicitud de jerarquía de zonas",
            mensajeExito: "Jerarquía de zonas obtenida",
            obtenerTotalRaices: respuesta => respuesta.Zonas.Count,
            ejecutarCasoDeUso: (id, ct) => _obtenerJerarquiaZonasCasoDeUso.EjecutarAsync(id, ct),
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Obtiene una zona por su ID con su información completa
    /// </summary>
    /// <param name="idZona">ID de la zona</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Detalle de la zona</returns>
    /// <response code="200">Zona obtenida exitosamente</response>
    /// <response code="404">Zona no encontrada</response>
    [HttpGet("{idZona}")]
    [ProducesResponseType(typeof(RespuestaApi<ZonaDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> ObtenerZonaPorId(
        [FromRoute] Guid idZona,
        CancellationToken cancellationToken = default)
    {
        return ObtenerPorIdAsync(
            idEntidad: idZona,
            accion: "ObtenerZonaPorId",
            nombreEntidad: "Zona",
            obtenerNombreEntidad: respuesta => respuesta.NombreZona,
            ejecutarCasoDeUso: (id, ct) => _obtenerZonaPorIdCasoDeUso.EjecutarAsync(id, ct),
            cancellationToken: cancellationToken);
    }
}
