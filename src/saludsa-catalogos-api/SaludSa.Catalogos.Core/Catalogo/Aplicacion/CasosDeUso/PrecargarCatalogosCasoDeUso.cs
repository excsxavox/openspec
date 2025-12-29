using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Utilities;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para precargar todos los catálogos de Affinity en Redis
/// 100% dinámico - agregar catálogos solo editando appsettings.json
/// No requiere crear entidades tipadas ni modificar código
/// </summary>
public class PrecargarCatalogosCasoDeUso : IPrecargarCatalogosCasoDeUso
{
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly IServicioCache _cache;
    private readonly ILogger<PrecargarCatalogosCasoDeUso> _logger;
    private readonly CacheOptions _cacheOptions;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;

    public PrecargarCatalogosCasoDeUso(
        IServicioAffinityCliente affinityCliente,
        IServicioCache cache,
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
        object solicitud,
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

        // 2. Precargar catálogos base (sin dependencias ni parámetros múltiples)
        var catalogosBase = _catalogosConfig
            .Where(c => c.Value.Precargable 
                && string.IsNullOrEmpty(c.Value.UsarDataDe) 
                && (c.Value.Parametros == null || !c.Value.Parametros.Any()))
            .ToList();

        _logger.LogInformation("Precargando {Cantidad} catálogos base", catalogosBase.Count);

        foreach (var (nombreCatalogo, config) in catalogosBase)
        {
            await PrecargarCatalogoSimpleAsync(
                nombreCatalogo, 
                config, 
                expiracionCatalogos, 
                catalogosActualizados, 
                cancellationToken);
        }

        // 3. Precargar catálogos con 1 parámetro dependiente (legacy)
        var catalogosDependientes = _catalogosConfig
            .Where(c => c.Value.Precargable 
                && !string.IsNullOrEmpty(c.Value.UsarDataDe)
                && (c.Value.Parametros == null || !c.Value.Parametros.Any()))
            .ToList();

        _logger.LogInformation("Precargando {Cantidad} catálogos con 1 dependencia", catalogosDependientes.Count);

        foreach (var (nombreCatalogo, config) in catalogosDependientes)
        {
            // Determinar expiración dinámicamente basado en configuración
            var expiracion = config.UsarExpiracionPlanes ? expiracionPlanes : expiracionCatalogos;
            
            await PrecargarCatalogoDependienteAsync(
                nombreCatalogo, 
                config, 
                expiracion,
                catalogosActualizados, 
                cancellationToken);
        }

        // 4. Precargar catálogos con múltiples parámetros (NUEVO)
        var catalogosMultiParametro = _catalogosConfig
            .Where(c => c.Value.Precargable 
                && c.Value.Parametros != null 
                && c.Value.Parametros.Any())
            .ToList();

        if (catalogosMultiParametro.Any())
        {
            _logger.LogInformation("Precargando {Cantidad} catálogos con múltiples parámetros", catalogosMultiParametro.Count);

            foreach (var (nombreCatalogo, config) in catalogosMultiParametro)
            {
                await PrecargarCatalogoMultiParametroAsync(
                    nombreCatalogo, 
                    config, 
                    expiracionCatalogos,
                    catalogosActualizados, 
                    cancellationToken);
            }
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
    private async Task PrecargarCatalogoDependienteAsync(
        string nombreCatalogo,
        CatalogoConfig config,
        TimeSpan expiracion,
        List<string> catalogosActualizados,
        CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrEmpty(config.UsarDataDe))
            {
                _logger.LogWarning("Catálogo {Catalogo} requiere origen pero no está configurado", nombreCatalogo);
                return;
            }

            // Obtener catálogo origen desde cache (JSON raw sin deserializar)
            var claveOrigen = $"affinity:catalogos:{config.UsarDataDe}";
            var jsonOrigen = await _cache.ObtenerRawAsync(claveOrigen, cancellationToken);

            if (string.IsNullOrEmpty(jsonOrigen))
            {
                _logger.LogWarning("No hay datos en catálogo origen: {CatalogoOrigen}", config.UsarDataDe);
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
                _logger.LogError(ex, "Error al parsear JSON de catálogo origen: {CatalogoOrigen}", config.UsarDataDe);
                return;
            }

            if (datosOrigen.ValueKind != JsonValueKind.Array)
            {
                _logger.LogWarning("Catálogo origen {CatalogoOrigen} no es un array, tipo: {TipoValor}", 
                    config.UsarDataDe, datosOrigen.ValueKind);
                return;
            }

            var totalItemsOrigen = datosOrigen.GetArrayLength();

            // Extraer valores de la propiedad especificada
            var propiedadExtraer = config.ExtraerPropiedad ?? "id";
            var valoresAPrecargar = ExtraerIdsDeJsonElement(nombreCatalogo, config, datosOrigen, propiedadExtraer);

            // Precargar para cada valor usando el parámetro especificado
            foreach (var valor in valoresAPrecargar)
            {
                await PrecargarConParametroAsync(
                    nombreCatalogo,
                    config,
                    valor,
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
    /// 100% dinámico basado en configuración
    /// </summary>
    private List<long> ExtraerIdsDeJsonElement(string nombreCatalogo, CatalogoConfig config, JsonElement arrayData, string propiedadId)
    {
        var ids = new List<long>();
        var itemsProcesados = 0;
        var itemsFiltrados = 0;
        var idsPropiedadNoEncontrada = 0;

        try
        {
            foreach (var elemento in arrayData.EnumerateArray())
            {
                itemsProcesados++;
                
                // Aplicar filtros según la configuración del catálogo (100% dinámico)
                if (!DebeIncluirItemEnPrecarga(nombreCatalogo, config, elemento))
                {
                    itemsFiltrados++;
                    continue;
                }

                // Extraer el ID (puede venir como int o como float desde Affinity)
                if (elemento.TryGetProperty(propiedadId, out var idProperty))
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
    /// 100% dinámico basado en configuración
    /// </summary>
    private bool DebeIncluirItemEnPrecarga(string nombreCatalogo, CatalogoConfig config, JsonElement item)
    {
        // Si el catálogo requiere filtrar sponsors activos, aplicar el filtro
        if (config.FiltrarSponsorsActivos)
        {
            // Verificar classification_id (puede venir como int o long)
            var tieneClassificationId = item.TryGetProperty("classification_id", out var classificationId);
            if (!tieneClassificationId)
                return false;

            long classId;
            if (!classificationId.TryGetInt64(out classId))
            {
                // Si no es long, intentar como int
                if (!classificationId.TryGetInt32(out var classIdInt))
                    return false;
                classId = classIdInt;
            }

            if (classId != Constantes.Affinity.ClassificationIdSponsor)
                return false;

            // Verificar status (case-insensitive para compatibilidad)
            if (!item.TryGetProperty("status", out var status))
                return false;

            var statusStr = status.GetString();
            if (string.IsNullOrEmpty(statusStr))
                return false;

            // Comparar case-insensitive para manejar "ACTIVO", "activo", "Activo", etc.
            return statusStr.Equals(Constantes.Affinity.StatusActivo, StringComparison.OrdinalIgnoreCase);
        }

        // Por defecto, incluir todos los items
        return true;
    }

    /// <summary>
    /// Precarga un catálogo usando un parámetro específico
    /// 100% dinámico - guarda JSON string directamente
    /// </summary>
    private async Task PrecargarConParametroAsync(
        string nombreCatalogo,
        CatalogoConfig config,
        long valor,
        TimeSpan expiracion,
        List<string> catalogosActualizados,
        CancellationToken cancellationToken)
    {
        try
        {
            // Construir diccionario de parámetros usando el nombre configurado
            var nombreParametro = config.EnviarComo ?? "id";
            var parametros = new Dictionary<string, string>
            {
                { nombreParametro, valor.ToString() }
            };

            // Obtener datos con el parámetro especificado
            var jsonDatos = await _affinityCliente.ObtenerCatalogoAsync(nombreCatalogo, parametros, cancellationToken);

            var claveCatalogo = $"affinity:catalogos:{nombreCatalogo}:{nombreParametro}={valor}";
            
            await _cache.GuardarAsync(claveCatalogo, jsonDatos, expiracion, cancellationToken);

            catalogosActualizados.Add($"{nombreCatalogo}:{nombreParametro}={valor}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al precargar {Catalogo} con parámetro {Parametro}={Valor}", 
                nombreCatalogo, config.EnviarComo, valor);
        }
    }

    /// <summary>
    /// Precarga un catálogo con múltiples parámetros
    /// Genera producto cartesiano de todas las combinaciones posibles
    /// </summary>
    private async Task PrecargarCatalogoMultiParametroAsync(
        string nombreCatalogo,
        CatalogoConfig config,
        TimeSpan expiracion,
        List<string> catalogosActualizados,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Precargando catálogo multi-parámetro: {Catalogo} con {Cantidad} parámetros", 
                nombreCatalogo, config.Parametros!.Count);

            // 1. Obtener valores de cada parámetro desde sus catálogos origen
            var listaDeValores = new List<List<(string parametro, string valor)>>();

            foreach (var parametro in config.Parametros!)
            {
                var valores = await ObtenerValoresDeParametroAsync(parametro, cancellationToken);
                
                if (!valores.Any())
                {
                    _logger.LogWarning("Catálogo origen {Origen} no tiene datos para parámetro {Parametro}", 
                        parametro.UsarDataDe, parametro.EnviarComo);
                    return; // No hay datos, no precargar
                }

                listaDeValores.Add(valores);
                _logger.LogDebug("Parámetro {Parametro}: {Cantidad} valores desde {Origen}", 
                    parametro.EnviarComo, valores.Count, parametro.UsarDataDe);
            }

            // 2. Generar producto cartesiano (todas las combinaciones)
            var combinaciones = GenerarCombinaciones(listaDeValores);
            
            _logger.LogInformation("Generadas {Cantidad} combinaciones para {Catalogo}. Iniciando precarga...", 
                combinaciones.Count, nombreCatalogo);

            // 3. Precargar cada combinación
            var contador = 0;
            foreach (var combo in combinaciones)
            {
                await PrecargarConCombinacionAsync(
                    nombreCatalogo,
                    combo,
                    expiracion,
                    catalogosActualizados,
                    cancellationToken);
                
                contador++;
                if (contador % 50 == 0)
                {
                    _logger.LogInformation("Progreso {Catalogo}: {Actual}/{Total} combinaciones precargadas", 
                        nombreCatalogo, contador, combinaciones.Count);
                }
            }

            _logger.LogInformation("Catálogo {Catalogo} precargado: {Total} combinaciones", 
                nombreCatalogo, combinaciones.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al precargar catálogo multi-parámetro: {Catalogo}", nombreCatalogo);
        }
    }

    /// <summary>
    /// Obtiene valores de un parámetro desde su catálogo origen
    /// </summary>
    private async Task<List<(string parametro, string valor)>> ObtenerValoresDeParametroAsync(
        ParametroConfig parametro,
        CancellationToken cancellationToken)
    {
        var valores = new List<(string parametro, string valor)>();

        try
        {
            // Obtener catálogo origen desde Redis
            var claveOrigen = $"affinity:catalogos:{parametro.UsarDataDe}";
            var jsonOrigen = await _cache.ObtenerRawAsync(claveOrigen, cancellationToken);

            if (string.IsNullOrEmpty(jsonOrigen))
            {
                _logger.LogWarning("No hay datos en catálogo origen: {Origen}", parametro.UsarDataDe);
                return valores;
            }

            // Parsear JSON
            var datosOrigen = JsonSerializer.Deserialize<JsonElement>(jsonOrigen);

            if (datosOrigen.ValueKind != JsonValueKind.Array)
            {
                _logger.LogWarning("Catálogo origen {Origen} no es un array", parametro.UsarDataDe);
                return valores;
            }

            // Extraer valores de la propiedad especificada
            // Obtener config del catálogo origen para aplicar filtros dinámicamente
            var configOrigen = _catalogosConfig.ContainsKey(parametro.UsarDataDe) 
                ? _catalogosConfig[parametro.UsarDataDe] 
                : new CatalogoConfig();
            
            foreach (var elemento in datosOrigen.EnumerateArray())
            {
                // Aplicar filtros dinámicamente según configuración del catálogo origen
                if (!DebeIncluirItemEnPrecarga(parametro.UsarDataDe, configOrigen, elemento))
                {
                    continue;
                }

                if (elemento.TryGetProperty(parametro.ExtraerPropiedad, out var valorProperty))
                {
                    string valor;
                    if (valorProperty.TryGetInt64(out var valorInt))
                    {
                        valor = valorInt.ToString();
                    }
                    else if (valorProperty.TryGetDouble(out var valorDouble))
                    {
                        valor = ((long)valorDouble).ToString();
                    }
                    else if (valorProperty.ValueKind == JsonValueKind.String)
                    {
                        valor = valorProperty.GetString() ?? string.Empty;
                    }
                    else
                    {
                        continue; // No es un tipo válido
                    }

                    valores.Add((parametro.EnviarComo, valor));
                }
            }

            return valores;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener valores de parámetro desde {Origen}", parametro.UsarDataDe);
            return valores;
        }
    }

    /// <summary>
    /// Genera producto cartesiano de listas de valores
    /// Ejemplo: [[A,B], [1,2]] → [[A,1], [A,2], [B,1], [B,2]]
    /// </summary>
    private List<Dictionary<string, string>> GenerarCombinaciones(
        List<List<(string parametro, string valor)>> listaDeValores)
    {
        var resultado = new List<Dictionary<string, string>>();

        if (!listaDeValores.Any())
        {
            return resultado;
        }

        // Inicializar con la primera lista
        foreach (var (parametro, valor) in listaDeValores[0])
        {
            resultado.Add(new Dictionary<string, string> { { parametro, valor } });
        }

        // Combinar con las demás listas
        for (int i = 1; i < listaDeValores.Count; i++)
        {
            var nuevasCombinaciones = new List<Dictionary<string, string>>();

            foreach (var combinacionActual in resultado)
            {
                foreach (var (parametro, valor) in listaDeValores[i])
                {
                    var nuevaCombinacion = new Dictionary<string, string>(combinacionActual)
                    {
                        { parametro, valor }
                    };
                    nuevasCombinaciones.Add(nuevaCombinacion);
                }
            }

            resultado = nuevasCombinaciones;
        }

        return resultado;
    }

    /// <summary>
    /// Precarga una combinación específica de parámetros
    /// </summary>
    private async Task PrecargarConCombinacionAsync(
        string nombreCatalogo,
        Dictionary<string, string> parametros,
        TimeSpan expiracion,
        List<string> catalogosActualizados,
        CancellationToken cancellationToken)
    {
        try
        {
            // Obtener datos con la combinación de parámetros
            var jsonDatos = await _affinityCliente.ObtenerCatalogoAsync(nombreCatalogo, parametros, cancellationToken);

            // Construir clave de Redis con parámetros ordenados
            var paramsOrdenados = string.Join("&", 
                parametros.OrderBy(p => p.Key)
                         .Select(p => $"{p.Key}={p.Value}"));
            var claveCatalogo = $"affinity:catalogos:{nombreCatalogo}:{paramsOrdenados}";

            await _cache.GuardarAsync(claveCatalogo, jsonDatos, expiracion, cancellationToken);
            catalogosActualizados.Add($"{nombreCatalogo}:{paramsOrdenados}");
        }
        catch (Exception ex)
        {
            var paramsInfo = string.Join(", ", parametros.Select(p => $"{p.Key}={p.Value}"));
            _logger.LogError(ex, "Error al precargar {Catalogo} con parámetros: {Parametros}", 
                nombreCatalogo, paramsInfo);
        }
    }
}
