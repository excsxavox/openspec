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
    /// Obtiene la jerarquía de lugares de la compañía.
    /// Si filtrarPorUsuario es true y el usuario tiene lugares asignados (UsuarioLugar), solo se devuelven esos lugares y sus hijos.
    /// Si filtrarPorUsuario es false o no se envía, se devuelve la jerarquía completa de la compañía.
    /// </summary>
    /// <remarks>
    /// Si no se proporciona idCompania, se obtiene del token JWT.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="idCompania">ID de la compañía (opcional, se toma del token si no se proporciona)</param>
    /// <param name="filtrarPorUsuario">Si es true, filtra a solo los lugares del usuario autenticado y sus hijos; si es false o se omite, devuelve toda la jerarquía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Jerarquía de lugares (filtrada por usuario solo si filtrarPorUsuario=true; en caso contrario, toda la compañía)</returns>
    /// <response code="200">Jerarquía de lugares obtenida exitosamente</response>
    /// <response code="400">Error de validación (idCompania inválido o no encontrado en token)</response>
    /// <response code="404">No se encontraron lugares para la compañía</response>
    [HttpGet("compania/{idCompania?}")]
    [ProducesResponseType(typeof(RespuestaApi<JerarquiaLugaresRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerJerarquiaLugares(
        [FromRoute] Guid? idCompania = null,
        [FromQuery] bool filtrarPorUsuario = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idCompaniaFinal = ObtenerIdCompania(idCompania);
            Guid? idUsuario = filtrarPorUsuario ? User.ObtenerIdUsuario() : null;

            var resultado = await _obtenerJerarquiaLugaresCasoDeUso.EjecutarAsync(
                idCompaniaFinal,
                idUsuario,
                cancellationToken);

            return this.Ok(resultado, "Jerarquía de lugares obtenida exitosamente");
        }
        catch (ArgumentException ex)
        {
            LogWarningValidacion(ex, "ObtenerJerarquiaLugares");
            return this.BadRequest("IdCompania requerido", ex.Message);
        }
        catch (Exception ex)
        {
            return ManejarExcepcion(ex, "Error al obtener la jerarquía de lugares");
        }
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
