using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales;

namespace SaludSa.Usuarios.Api.PuntosFinales.Lugar.v1;

/// <summary>
/// Controlador para gestión de lugares jerárquicos
/// </summary>
[ApiController]
[Route("api/lugares/v1")]
[Produces("application/json")]
[Authorize]
public class LugarControlador : JerarquiaControladorBase<LugarControlador>
{
    private readonly IObtenerJerarquiaLugaresCasoDeUso _obtenerJerarquiaLugaresCasoDeUso;
    private readonly IObtenerLugarPorIdCasoDeUso _obtenerLugarPorIdCasoDeUso;

    /// <summary>
    /// Constructor del controlador de lugares
    /// </summary>
    /// <param name="obtenerJerarquiaLugaresCasoDeUso">Caso de uso para obtener jerarquía de lugares</param>
    /// <param name="obtenerLugarPorIdCasoDeUso">Caso de uso para obtener lugar por ID</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public LugarControlador(
        IObtenerJerarquiaLugaresCasoDeUso obtenerJerarquiaLugaresCasoDeUso,
        IObtenerLugarPorIdCasoDeUso obtenerLugarPorIdCasoDeUso,
        ILoggerPort loggerEventGrid)
        : base(loggerEventGrid)
    {
        _obtenerJerarquiaLugaresCasoDeUso = obtenerJerarquiaLugaresCasoDeUso;
        _obtenerLugarPorIdCasoDeUso = obtenerLugarPorIdCasoDeUso;
    }

    /// <summary>
    /// Obtiene todas las lugares jerárquicos de una compañía usando el patrón Composite
    /// </summary>
    /// <remarks>
    /// Si no se proporciona idCompania, se obtiene del token JWT.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="idCompania">ID de la compañía (opcional, se toma del token si no se proporciona)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Jerarquía completa de lugares de la compañía</returns>
    /// <response code="200">Jerarquía de lugares obtenida exitosamente</response>
    /// <response code="400">Error de validación (idCompania inválido o no encontrado en token)</response>
    /// <response code="404">No se encontraron lugares para la compañía</response>
    [HttpGet("compania/{idCompania?}")]
    [ProducesResponseType(typeof(RespuestaApi<JerarquiaLugaresRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> ObtenerJerarquiaLugares(
        [FromRoute] Guid? idCompania = null,
        CancellationToken cancellationToken = default)
    {
        return ObtenerJerarquiaAsync(
            idCompania: idCompania,
            accion: "ObtenerJerarquiaLugares",
            mensajeSolicitud: "Solicitud de jerarquía de lugares",
            mensajeExito: "Jerarquía de lugares obtenida",
            obtenerTotalRaices: respuesta => respuesta.Lugares.Count,
            ejecutarCasoDeUso: (id, ct) => _obtenerJerarquiaLugaresCasoDeUso.EjecutarAsync(id, ct),
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Obtiene un lugar por su ID con su información completa
    /// </summary>
    /// <param name="idLugar">ID del lugar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Detalle del lugar</returns>
    /// <response code="200">Lugar obtenido exitosamente</response>
    /// <response code="404">Lugar no encontrado</response>
    [HttpGet("{idLugar}")]
    [ProducesResponseType(typeof(RespuestaApi<LugarDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> ObtenerLugarPorId(
        [FromRoute] Guid idLugar,
        CancellationToken cancellationToken = default)
    {
        return ObtenerPorIdAsync(
            idEntidad: idLugar,
            accion: "ObtenerLugarPorId",
            nombreEntidad: "Lugar",
            obtenerNombreEntidad: respuesta => respuesta.NombreLugar,
            ejecutarCasoDeUso: (id, ct) => _obtenerLugarPorIdCasoDeUso.EjecutarAsync(id, ct),
            cancellationToken: cancellationToken);
    }
}
