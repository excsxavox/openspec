using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para precargar todos los catálogos de Affinity en Redis
/// 100% dinámico - agregar catálogos solo editando appsettings.json
/// No requiere crear entidades tipadas ni modificar código
/// </summary>
public class PrecargarCatalogosCasoDeUso
{
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ICachePort _cache;
    private readonly ILogger<PrecargarCatalogosCasoDeUso> _logger;
    private readonly CacheOptions _cacheOptions;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;

    public PrecargarCatalogosCasoDeUso(
        IAffinityClientePort affinityCliente,
        ICachePort cache,
        ILogger<PrecargarCatalogosCasoDeUso> logger,
        IOptions<CacheOptions> cacheOptions,
        IOptions<AffinityEndpointsOptions> catalogosOptions)
    {
        _affinityCliente = affinityCliente;
        _cache = cache;
        _logger = logger;
        _cacheOptions = cacheOptions.Value;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
        
        _logger.LogInformation(
            "PrecargarCatalogosCasoDeUso inicializado con {Cantidad} catálogos configurados (100% dinámico)",
            _catalogosConfig.Count);
    }

    public async Task<PrecargarCatalogosDto> EjecutarAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando precarga DINÁMICA de catálogos de Affinity");
        _logger.LogInformation("Configuración de caché - Catálogos: {CatalogosHoras}h, Planes: {PlanesHoras}h", 
            _cacheOptions.ExpiracionCatalogosHoras, 
            _cacheOptions.ExpiracionPlanesHoras);

        var catalogosActualizados = new List<string>();

        // 1. Autenticar
        _logger.LogInformation("Autenticando en Affinity...");
        await _affinityCliente.AutenticarAsync(cancellationToken);
        _logger.LogInformation("Autenticación exitosa");

        var expiracionCatalogos = _cacheOptions.ExpiracionCatalogos;
        var expiracionPlanes = _cacheOptions.ExpiracionPlanes;

        // 2. Precargar catálogos simples (los que no requieren ID)
        var catalogosSimples = _catalogosConfig
            .Where(c => c.Value.Precargable && !c.Value.RequiereId)
            .ToList();

        _logger.LogInformation("Precargando {Cantidad} catálogos simples", catalogosSimples.Count);

        foreach (var (nombreCatalogo, config) in catalogosSimples)
        {
            await PrecargarCatalogoSimpleAsync(
                nombreCatalogo, 
                config, 
                expiracionCatalogos, 
                catalogosActualizados, 
                cancellationToken);
        }

        // 3. Precargar catálogos que requieren ID (ciudades, planes, zonificación)
        var catalogosConId = _catalogosConfig
            .Where(c => c.Value.Precargable && c.Value.RequiereId && !string.IsNullOrEmpty(c.Value.CatalogoOrigen))
            .ToList();

        _logger.LogInformation("Precargando {Cantidad} catálogos con dependencias", catalogosConId.Count);

        foreach (var (nombreCatalogo, config) in catalogosConId)
        {
            await PrecargarCatalogoConIdAsync(
                nombreCatalogo, 
                config, 
                nombreCatalogo == "planes" ? expiracionPlanes : expiracionCatalogos,
                catalogosActualizados, 
                cancellationToken);
        }

        _logger.LogInformation("Precarga finalizada. Catálogos actualizados: {Cantidad}",
            catalogosActualizados.Count);

        return new PrecargarCatalogosDto(
            CatalogosActualizados: catalogosActualizados.Count,
            Catalogos: catalogosActualizados,
            FechaPrecarga: DateTime.UtcNow
        );
    }

    /// <summary>
    /// Precarga un catálogo simple (sin parámetros ID)
    /// 100% dinámico - guarda JSON string directamente
    /// </summary>
    private async Task PrecargarCatalogoSimpleAsync(
        string nombreCatalogo,
        CatalogoConfig config,
        TimeSpan expiracion,
        List<string> catalogosActualizados,
        CancellationToken cancellationToken)
    {
        try
        {
            // Obtener datos como JSON string (más eficiente)
            var jsonDatos = await _affinityCliente.ObtenerCatalogoAsync(nombreCatalogo, null, cancellationToken);

            var claveCatalogo = $"affinity:catalogos:{nombreCatalogo}";
            await _cache.GuardarAsync(claveCatalogo, jsonDatos, expiracion, cancellationToken);

            catalogosActualizados.Add(nombreCatalogo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al precargar catálogo: {Catalogo}", nombreCatalogo);
        }
    }

    /// <summary>
    /// Precarga un catálogo que requiere IDs desde otro catálogo
    /// Ejemplo: ciudades requiere IDs de provincias, planes requiere IDs de empresas
    /// 100% dinámico - trabaja con JsonElement
    /// </summary>
    private async Task PrecargarCatalogoConIdAsync(
        string nombreCatalogo,
        CatalogoConfig config,
        TimeSpan expiracion,
        List<string> catalogosActualizados,
        CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrEmpty(config.CatalogoOrigen))
            {
                _logger.LogWarning("Catálogo {Catalogo} requiere origen pero no está configurado", nombreCatalogo);
                return;
            }

            // Obtener catálogo origen desde cache (JSON raw sin deserializar)
            var claveOrigen = $"affinity:catalogos:{config.CatalogoOrigen}";
            var jsonOrigen = await _cache.ObtenerRawAsync(claveOrigen, cancellationToken);

            if (string.IsNullOrEmpty(jsonOrigen))
            {
                _logger.LogWarning("No hay datos en catálogo origen: {CatalogoOrigen}", config.CatalogoOrigen);
                return;
            }

            // Parsear el JSON string a JsonElement
            JsonElement datosOrigen;
            try
            {
                datosOrigen = JsonSerializer.Deserialize<JsonElement>(jsonOrigen);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al parsear JSON de catálogo origen: {CatalogoOrigen}", config.CatalogoOrigen);
                return;
            }

            if (datosOrigen.ValueKind != JsonValueKind.Array)
            {
                _logger.LogWarning("Catálogo origen {CatalogoOrigen} no es un array, tipo: {TipoValor}", 
                    config.CatalogoOrigen, datosOrigen.ValueKind);
                return;
            }

            var totalItemsOrigen = datosOrigen.GetArrayLength();

            // Filtrar según tipo de catálogo y extraer IDs
            var propiedadBuscar = config.PropiedadIdOrigen ?? "id";
            var idsAPrecargar = ExtraerIdsDeJsonElement(nombreCatalogo, datosOrigen, propiedadBuscar);

            // Precargar para cada ID
            foreach (var id in idsAPrecargar)
            {
                await PrecargarCatalogoConIdIndividualAsync(
                    nombreCatalogo,
                    id,
                    expiracion,
                    catalogosActualizados,
                    cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al precargar {Catalogo} con IDs", nombreCatalogo);
        }
    }

    /// <summary>
    /// Extrae IDs de un JsonElement según reglas de filtrado
    /// Aplica filtros específicos para planes, zonificación, etc.
    /// </summary>
    private List<long> ExtraerIdsDeJsonElement(string nombreCatalogo, JsonElement arrayData, string propiedadId)
    {
        var ids = new List<long>();
        var itemsProcesados = 0;
        var itemsFiltrados = 0;
        var idsPropiedadNoEncontrada = 0;

        try
        {
            foreach (var item in arrayData.EnumerateArray())
            {
                itemsProcesados++;
                
                // Aplicar filtros según el catálogo
                if (!DebeIncluirItemEnPrecarga(nombreCatalogo, item))
                {
                    itemsFiltrados++;
                    continue;
                }

                // Extraer el ID (puede venir como int o como float desde Affinity)
                if (item.TryGetProperty(propiedadId, out var idProperty))
                {
                    long id;
                    if (idProperty.TryGetInt64(out id))
                    {
                        ids.Add(id);
                    }
                    else if (idProperty.TryGetDouble(out var idDouble))
                    {
                        // Affinity a veces retorna números como flotantes (1.0, 2.0, etc.)
                        id = (long)idDouble;
                        ids.Add(id);
                    }
                    else
                    {
                        _logger.LogWarning("Propiedad '{Propiedad}' encontrada pero no es un número válido: {Valor} (tipo: {Tipo})", 
                            propiedadId, idProperty.ToString(), idProperty.ValueKind);
                    }
                }
                else
                {
                    idsPropiedadNoEncontrada++;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al extraer IDs de {Catalogo}", nombreCatalogo);
        }

        return ids;
    }

    /// <summary>
    /// Determina si un item debe incluirse en la precarga según reglas específicas
    /// Trabaja con JsonElement para máxima flexibilidad
    /// </summary>
    private bool DebeIncluirItemEnPrecarga(string nombreCatalogo, JsonElement item)
    {
        return nombreCatalogo switch
        {
            "planes" => // Solo sponsors activos (classification_id == 4, status == "ACTIVO")
                item.TryGetProperty("classification_id", out var classificationId) &&
                classificationId.TryGetInt32(out var classId) && classId == 4 &&
                item.TryGetProperty("status", out var status) &&
                status.GetString() == "ACTIVO",

            "zonificacion" => // Solo empresas activas
                item.TryGetProperty("status", out var statusZon) &&
                statusZon.GetString() == "ACTIVO",

            _ => true // Por defecto, incluir todos
        };
    }

    /// <summary>
    /// Precarga un catálogo individual con un ID específico
    /// 100% dinámico - guarda JSON string directamente
    /// </summary>
    private async Task PrecargarCatalogoConIdIndividualAsync(
        string nombreCatalogo,
        long id,
        TimeSpan expiracion,
        List<string> catalogosActualizados,
        CancellationToken cancellationToken)
    {
        try
        {
            // Obtener datos como JSON string
            var jsonDatos = await _affinityCliente.ObtenerCatalogoAsync(nombreCatalogo, id, cancellationToken);

            var claveCatalogo = $"affinity:catalogos:{nombreCatalogo}:{id}";
            await _cache.GuardarAsync(claveCatalogo, jsonDatos, expiracion, cancellationToken);

            catalogosActualizados.Add($"{nombreCatalogo}:{id}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al precargar {Catalogo} con ID {Id}", nombreCatalogo, id);
        }
    }

}


