using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

namespace SaludSa.Perfil.Api.PuntosFinales.Perfil.v1;

/// <summary>
/// Controlador para operaciones relacionadas con el perfil del usuario
/// </summary>
[ApiController]
[Route("api/perfil")]
public class PerfilControlador : ControllerBase
{
    private readonly ObtenerMenuUsuarioCasoDeUso _obtenerMenuCasoDeUso;
    private readonly ILogger<PerfilControlador> _logger;

    public PerfilControlador(
        ObtenerMenuUsuarioCasoDeUso obtenerMenuCasoDeUso,
        ILogger<PerfilControlador> logger)
    {
        _obtenerMenuCasoDeUso = obtenerMenuCasoDeUso;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene el menú completo del usuario autenticado basado en su perfil
    /// </summary>
    /// <remarks>
    /// Obtiene el ID del usuario desde el token JWT.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <response code="200">Menú obtenido exitosamente</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="404">No se encontró perfil activo para el usuario</response>
    [HttpGet("mi-menu")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerMiMenu(CancellationToken cancellationToken)
    {
        try
        {
            // Obtener ID del usuario desde el token JWT
            var idUsuario = User.ObtenerIdUsuario();
            
            _logger.LogInformation("Usuario {IdUsuario} solicitando su menú", idUsuario);

            var resultado = await _obtenerMenuCasoDeUso.EjecutarAsync(idUsuario, cancellationToken);

            return this.Ok(resultado, "Menú obtenido exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Acceso no autorizado al obtener menú");
            return this.BadRequest("Token inválido o no proporcionado", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener menú del usuario");
            return this.InternalServerError("Error al obtener el menú. Intente nuevamente.");
        }
    }
}

