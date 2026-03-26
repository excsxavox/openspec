using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

/// <summary>
/// Controlador para obtener lugares por ID bajo la ruta /api/usuarios/v1/lugar
/// </summary>
[ApiController]
[Route("api/usuarios/v1/lugar")]
[Produces("application/json")]
[Authorize]
public class LugarUsuarioControlador : ControllerBase
{
    private readonly IObtenerLugarPorIdCasoDeUso _obtenerLugarPorIdCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del controlador de lugares de usuario
    /// </summary>
    /// <param name="obtenerLugarPorIdCasoDeUso">Caso de uso para obtener lugar por ID</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones</param>
    public LugarUsuarioControlador(
        IObtenerLugarPorIdCasoDeUso obtenerLugarPorIdCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _obtenerLugarPorIdCasoDeUso = obtenerLugarPorIdCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerLugarPorIdCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
    public async Task<IActionResult> ObtenerLugarPorId(
        [FromRoute] Guid idLugar,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerLugarPorIdCasoDeUso.EjecutarAsync(idLugar, cancellationToken);
            return this.Ok(resultado, "Lugar obtenido exitosamente");
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Error("Error de validación al obtener lugar por ID", ex);
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadNoEncontradaException ex)
        {
            _loggerEventGrid.Error("Lugar no encontrado", ex);
            return this.NotFound("Lugar no encontrado", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener lugar por ID", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el lugar");
        }
    }
}
