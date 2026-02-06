using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Api.PuntosFinales.Admin.v1;

/// <summary>
/// Endpoints de administración para el caché (Redis) de catálogos.
/// Uso: desarrollo y operaciones (limpiar caché antes de precarga manual).
/// </summary>
[ApiController]
[Route("api/catalogos/v1/admin/cache")]
[ApiExplorerSettings(GroupName = "Admin")]
public class CacheControlador : ControllerBase
{
    private const string PatronPorDefecto = "affinity:*";
    private readonly IServicioCache _cache;

    public CacheControlador(IServicioCache cache)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    /// <summary>
    /// Limpia las claves de Redis que coinciden con el patrón.
    /// Por defecto elimina todas las claves de catálogos Affinity (affinity:*).
    /// </summary>
    /// <param name="patron">Patrón opcional (ej: affinity:*, affinity:catalogos:*). Por defecto: affinity:*</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    [HttpPost("clear")]
    [ProducesResponseType(typeof(CacheClearResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> LimpiarCache(
        [FromQuery] string? patron,
        CancellationToken cancellationToken)
    {
        var patronUsar = string.IsNullOrWhiteSpace(patron) ? PatronPorDefecto : patron.Trim();
        var eliminadas = await _cache.LimpiarPorPatronAsync(patronUsar, cancellationToken);
        return Ok(new CacheClearResponse
        {
            Patron = patronUsar,
            ClavesEliminadas = eliminadas,
            Fecha = DateTime.UtcNow
        });
    }
}

/// <summary>
/// Respuesta del endpoint de limpieza de caché
/// </summary>
public record CacheClearResponse
{
    /// <summary>Patrón de claves que se limpió</summary>
    public string Patron { get; init; } = string.Empty;

    /// <summary>Cantidad de claves eliminadas en Redis</summary>
    public long ClavesEliminadas { get; init; }

    /// <summary>Fecha y hora de la operación (UTC)</summary>
    public DateTime Fecha { get; init; }
}
