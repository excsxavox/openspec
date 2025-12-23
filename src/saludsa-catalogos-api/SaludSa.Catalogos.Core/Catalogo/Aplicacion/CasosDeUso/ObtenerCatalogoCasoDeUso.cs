using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un catálogo desde Redis
/// 100% dinámico - retorna JsonElement para máxima flexibilidad
/// </summary>
public class ObtenerCatalogoCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly ILogger<ObtenerCatalogoCasoDeUso> _logger;

    public ObtenerCatalogoCasoDeUso(
        IServicioCache cache,
        ILogger<ObtenerCatalogoCasoDeUso> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene un catálogo desde caché de forma dinámica
    /// Mantiene firma genérica para compatibilidad pero internamente usa JsonElement
    /// </summary>
    public async Task<T?> EjecutarAsync<T>(
        string nombreCatalogo,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Obteniendo catálogo desde caché: {Catalogo}", nombreCatalogo);

        var clave = $"affinity:catalogos:{nombreCatalogo}";
        var datos = await _cache.ObtenerAsync<T>(clave, cancellationToken);

        if (datos == null)
        {
            _logger.LogWarning("Catálogo no encontrado en caché: {Catalogo}", nombreCatalogo);
        }
        else
        {
            _logger.LogInformation("Catálogo obtenido exitosamente desde caché: {Catalogo}", nombreCatalogo);
        }

        return datos;
    }
}


