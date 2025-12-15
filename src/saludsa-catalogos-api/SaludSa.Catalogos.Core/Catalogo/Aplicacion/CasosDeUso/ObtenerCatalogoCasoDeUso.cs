using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un catálogo desde Redis
/// </summary>
public class ObtenerCatalogoCasoDeUso
{
    private readonly ICachePort _cache;
    private readonly ILogger<ObtenerCatalogoCasoDeUso> _logger;

    public ObtenerCatalogoCasoDeUso(
        ICachePort cache,
        ILogger<ObtenerCatalogoCasoDeUso> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<ObtenerCatalogoRespuesta<T>> EjecutarAsync<T>(
        string nombreCatalogo,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Obteniendo catálogo desde caché: {Catalogo}", nombreCatalogo);

        var clave = $"affinity:catalogos:{nombreCatalogo}";
        var datos = await _cache.ObtenerAsync<T>(clave, cancellationToken);

        if (datos == null)
        {
            _logger.LogWarning("Catálogo no encontrado en caché: {Catalogo}", nombreCatalogo);
            return new ObtenerCatalogoRespuesta<T>(false, default, null);
        }

        _logger.LogInformation("Catálogo obtenido exitosamente desde caché: {Catalogo}", nombreCatalogo);
        return new ObtenerCatalogoRespuesta<T>(true, datos, DateTime.UtcNow);
    }
}


