using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Api.PuntosFinales.Compania.v1;

/// <summary>
/// Controlador para gestión de compañías
/// </summary>
[ApiController]
[Route("api/companias/v1")]
[Produces("application/json")]
[Authorize]
public class CompaniaControlador : ControllerBase
{
    private readonly ObtenerCompaniasJerarquicasCasoDeUso _obtenerCompaniasJerarquicasCasoDeUso;
    private readonly ILogger<CompaniaControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;

    public CompaniaControlador(
        ObtenerCompaniasJerarquicasCasoDeUso obtenerCompaniasJerarquicasCasoDeUso,
        ILogger<CompaniaControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
    {
        _obtenerCompaniasJerarquicasCasoDeUso = obtenerCompaniasJerarquicasCasoDeUso;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
    }

    /// <summary>
    /// Obtiene todas las compañías de la jerarquía desde la compañía del usuario autenticado hacia abajo
    /// </summary>
    /// <remarks>
    /// Obtiene el ID de compañía desde el token JWT.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de todas las compañías de la jerarquía</returns>
    /// <response code="200">Lista de compañías obtenida exitosamente</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="404">No se encontró la compañía del usuario</response>
    [HttpGet("jerarquia")]
    [ProducesResponseType(typeof(RespuestaApi<List<CompaniaItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerJerarquia(CancellationToken cancellationToken)
    {
        try
        {
            // Extraer IdCompania del token
            var idCompania = User.ObtenerIdCompania();
            
            if (!idCompania.HasValue)
            {
                _logger.LogWarning("No se encontró IdCompania en el token del usuario");
                return this.BadRequest("Token inválido o no proporcionado", "No se encontró información de compañía en el token");
            }

            _logger.LogInformation("Obteniendo compañías de la jerarquía para IdCompania: {IdCompania}", idCompania.Value);

            _loggerEventGrid.Info("Solicitud de compañías de la jerarquía", new Dictionary<string, string>
            {
                { "Accion", "ObtenerCompaniasJerarquia" },
                { "IdCompania", idCompania.Value.ToString() }
            });

            var resultado = await _obtenerCompaniasJerarquicasCasoDeUso.EjecutarAsync(idCompania.Value, cancellationToken);

            _loggerEventGrid.Info("Compañías obtenidas exitosamente", new Dictionary<string, string>
            {
                { "TotalCompanias", resultado.Count.ToString() }
            });

            return this.Ok(resultado, "Compañías obtenidas exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Acceso no autorizado al obtener compañías");
            return this.BadRequest("Token inválido o no proporcionado", ex.Message);
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            _logger.LogWarning(ex, "Compañía no encontrada");
            return this.NotFound("Compañía no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener compañías de la jerarquía");
            return this.ErrorDesdeExcepcion(ex, "Error al obtener las compañías de la jerarquía");
        }
    }
}

