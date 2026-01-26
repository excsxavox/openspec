using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para precargar todos los cat?logos de Affinity en Redis
/// 100% din?mico - agregar cat?logos solo editando appsettings.json
/// No requiere crear entidades tipadas ni modificar c?digo
/// </summary>
public class PrecargarCatalogosCasoDeUso : IPrecargarCatalogosCasoDeUso
{
    private const string ClaveCatalogo = "Catalogo";
    private const string ClaveRedis = "ClaveRedis";
    
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly IServicioCache _cache;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly CacheOptions _cacheOptions;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;

    public PrecargarCatalogosCasoDeUso(
        IServicioAffinityCliente affinityCliente,
        IServicioCache cache,
        ILoggerPort loggerEventGrid,
        IOptions<CacheOptions> cacheOptions,
        IOptions<AffinityEndpointsOptions> catalogosOptions)
    {
        _affinityCliente = affinityCliente;
        _cache = cache;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _cacheOptions = cacheOptions.Value;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
    }

    public async Task<PrecargarCatalogosDto> EjecutarAsync(
        object solicitud,
        CancellationToken cancellationToken = default)
    {
        var catalogosActualizados = new List<string>();

        // 1. Autenticar
        await _affinityCliente.AutenticarAsync(cancellationToken);

        var expiracionCatalogos = _cacheOptions.ExpiracionCatalogos;
        var expiracionPlanes = _cacheOptions.ExpiracionPlanes;

        // 2. Precargar cat?logos base (sin dependencias ni par?metros m?ltiples)
        var catalogosBase = _catalogosConfig
            .Where(c => c.Value.Precargable 
                && string.IsNullOrEmpty(c.Value.UsarDataDe) 
                && (c.Value.Parametros == null || c.Value.Parametros.Count == 0))
            .ToList();

        foreach (var (nombreCatalogo, _) in catalogosBase)
        {
            await PrecargarCatalogoSimpleAsync(
                nombreCatalogo, 
                expiracionCatalogos, 
                catalogosActualizados, 
                cancellationToken);
        }

        // 3. Precargar cat?logos con 1 par?metro dependiente (legacy)
        var catalogosDependientes = _catalogosConfig
            .Where(c => c.Value.Precargable 
                && !string.IsNullOrEmpty(c.Value.UsarDataDe)
                && (c.Value.Parametros == null || c.Value.Parametros.Count == 0))
            .ToList();

        foreach (var (nombreCatalogo, config) in catalogosDependientes)
        {
            // Determinar expiraci?n din?micamente basado en configuraci?n
            var expiracion = config.UsarExpiracionPlanes ? expiracionPlanes : expiracionCatalogos;
            
            await PrecargarCatalogoDependienteAsync(
                nombreCatalogo, 
                config, 
                expiracion,
                catalogosActualizados, 
                cancellationToken);
        }

        // 4. Precargar cat?logos con m?ltiples par?metros (NUEVO)
        var catalogosMultiParametro = _catalogosConfig
            .Where(c => c.Value.Precargable 
                && c.Value.Parametros != null 
                && c.Value.Parametros.Count > 0)
            .ToList();

        if (catalogosMultiParametro.Count > 0)
        {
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

        return new PrecargarCatalogosDto(
            CatalogosActualizados: catalogosActualizados.Count,
            Catalogos: catalogosActualizados,
            FechaPrecarga: DateTime.UtcNow
        );
    }

    /// <summary>
    /// Precarga un cat?logo simple (sin par?metros ID)
    /// 100% din?mico - guarda JSON string directamente
    /// </summary>
    private async Task PrecargarCatalogoSimpleAsync(
        string nombreCatalogo,
        TimeSpan expiracion,
        List<string> catalogosActualizados,
        CancellationToken cancellationToken)
    {
        try
        {
            _loggerEventGrid.Info(
                "Iniciando precarga de catálogo simple",
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo },
                    { "ExpiracionHoras", expiracion.TotalHours.ToString("F2") }
                });

            // Obtener datos como JSON string (más eficiente)
            _loggerEventGrid.Info(
                "Obteniendo datos de Affinity",
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo }
                });

            var jsonDatos = await _affinityCliente.ObtenerCatalogoAsync(nombreCatalogo, null, cancellationToken);

            var jsonLength = jsonDatos?.Length ?? 0;
            var jsonVacio = string.IsNullOrWhiteSpace(jsonDatos);
            var primeros200Chars = jsonDatos?.Length > 200 ? jsonDatos.Substring(0, 200) : jsonDatos ?? "null";

            _loggerEventGrid.Info(
                "Datos obtenidos de Affinity",
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo },
                    { "JsonLength", jsonLength.ToString() },
                    { "JsonVacio", jsonVacio.ToString() },
                    { "Primeros200Chars", primeros200Chars }
                });

            // Validar que se obtuvieron datos
            if (string.IsNullOrWhiteSpace(jsonDatos))
            {
                _loggerEventGrid.Error(
                    "JSON VACÍO al precargar catálogo - NO SE PUEDE GUARDAR",
                    null,
                    new Dictionary<string, string>
                    {
                        { ClaveCatalogo, nombreCatalogo }
                    });
                return;
            }

            var claveCatalogo = $"affinity:catalogos:{nombreCatalogo}";
            
            _loggerEventGrid.Info(
                "Llamando a GuardarAsync",
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo },
                    { ClaveRedis, claveCatalogo },
                    { "JsonLength", jsonDatos.Length.ToString() },
                    { "ExpiracionHoras", expiracion.TotalHours.ToString("F2") }
                });
            
            await _cache.GuardarAsync(claveCatalogo, jsonDatos, expiracion, cancellationToken);

            _loggerEventGrid.Info(
                "GuardarAsync completado, verificando existencia",
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo },
                    { "ClaveRedis", claveCatalogo }
                });

            // Esperar un momento para que Azure Redis Cache procese
            await Task.Delay(200, cancellationToken);

            // Verificar que se guardó correctamente
            var existe = await _cache.ExisteAsync(claveCatalogo, cancellationToken);
            
            _loggerEventGrid.Info(
                "Verificación de existencia completada",
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo },
                    { ClaveRedis, claveCatalogo },
                    { "Existe", existe.ToString() }
                });

            if (!existe)
            {
                _loggerEventGrid.Error(
                    "LA CLAVE NO EXISTE después de guardar - PROBLEMA CRÍTICO",
                    null,
                    new Dictionary<string, string>
                    {
                        { ClaveCatalogo, nombreCatalogo },
                        { ClaveRedis, claveCatalogo },
                        { "JsonLength", jsonDatos.Length.ToString() }
                    });
                
                // Intentar leer el valor raw para ver qué hay
                var valorRaw = await _cache.ObtenerRawAsync(claveCatalogo, cancellationToken);
                _loggerEventGrid.Info(
                    "Valor raw leído",
                    new Dictionary<string, string>
                    {
                        { ClaveCatalogo, nombreCatalogo },
                        { ClaveRedis, claveCatalogo },
                        { "ValorRawEsNull", (valorRaw == null).ToString() },
                        { "ValorRawLength", valorRaw?.Length.ToString() ?? "0" }
                    });
            }
            else
            {
                // Leer el valor para confirmar que tiene contenido
                var valorRaw = await _cache.ObtenerRawAsync(claveCatalogo, cancellationToken);
                if (string.IsNullOrWhiteSpace(valorRaw))
                {
                    _loggerEventGrid.Error(
                        "Clave existe pero valor está VACÍO",
                        null,
                        new Dictionary<string, string>
                        {
                            { ClaveCatalogo, nombreCatalogo },
                            { "ClaveRedis", claveCatalogo }
                        });
                }
                else
                {
                    var coincide = valorRaw.Length == jsonDatos.Length;
                    
                    _loggerEventGrid.Info(
                        "Precarga exitosa - clave y valor verificados",
                        new Dictionary<string, string>
                        {
                            { ClaveCatalogo, nombreCatalogo },
                            { ClaveRedis, claveCatalogo },
                            { "ValorLength", valorRaw.Length.ToString() },
                            { "CoincideConOriginal", coincide.ToString() }
                        });
                    catalogosActualizados.Add(nombreCatalogo);
                }
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al precargar cat?logo",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo }
                });
        }
    }

    /// <summary>
    /// Precarga un cat?logo que requiere IDs desde otro cat?logo
    /// Ejemplo: ciudades requiere IDs de provincias, planes requiere IDs de empresas
    /// 100% din?mico - trabaja con JsonElement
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
                return;
            }

            // Obtener cat?logo origen desde cache (JSON raw sin deserializar)
            var claveOrigen = $"affinity:catalogos:{config.UsarDataDe}";
            var jsonOrigen = await _cache.ObtenerRawAsync(claveOrigen, cancellationToken);

            if (string.IsNullOrEmpty(jsonOrigen))
            {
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
                _loggerEventGrid.Error(
                    "Error al parsear JSON de cat?logo origen",
                    ex,
                    new Dictionary<string, string>
                    {
                        { "CatalogoOrigen", config.UsarDataDe ?? string.Empty }
                    });
                return;
            }

            if (datosOrigen.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            // Extraer valores de la propiedad especificada
            var propiedadExtraer = config.ExtraerPropiedad ?? "id";
            var valoresAPrecargar = ExtraerIdsDeJsonElement(nombreCatalogo, config, datosOrigen, propiedadExtraer);

            // Precargar para cada valor usando el par?metro especificado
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
            _loggerEventGrid.Warning(
                "Error al precargar cat?logo con IDs",
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo },
                    { "Mensaje", ex.Message }
                });
        }
    }

    /// <summary>
    /// Extrae IDs de un JsonElement seg?n reglas de filtrado
    /// 100% din?mico basado en configuraci?n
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
                
                // Aplicar filtros seg?n la configuraci?n del cat?logo (100% din?mico)
                if (!DebeIncluirItemEnPrecarga(config, elemento))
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
                        // Affinity a veces retorna n?meros como flotantes (1.0, 2.0, etc.)
                        id = (long)idDouble;
                        ids.Add(id);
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
            _loggerEventGrid.Error(
                "Error al extraer IDs de cat?logo",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo }
                });
        }

        return ids;
    }

    /// <summary>
    /// Determina si un item debe incluirse en la precarga seg?n reglas espec?ficas
    /// Trabaja con JsonElement para m?xima flexibilidad
    /// 100% din?mico basado en configuraci?n
    /// </summary>
    private static bool DebeIncluirItemEnPrecarga(CatalogoConfig config, JsonElement item)
    {
        // Si el cat?logo requiere filtrar sponsors activos, aplicar el filtro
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

    private static string? ExtraerValorComoString(JsonElement valorProperty)
    {
        if (valorProperty.TryGetInt64(out var valorInt))
            return valorInt.ToString();
        
        if (valorProperty.TryGetDouble(out var valorDouble))
            return ((long)valorDouble).ToString();
        
        if (valorProperty.ValueKind == JsonValueKind.String)
            return valorProperty.GetString() ?? string.Empty;
        
        return null; // No es un tipo v?lido
    }

    /// <summary>
    /// Precarga un cat?logo usando un par?metro espec?fico
    /// 100% din?mico - guarda JSON string directamente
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
            // Construir diccionario de par?metros usando el nombre configurado
            var nombreParametro = config.EnviarComo ?? "id";
            var parametros = new Dictionary<string, string>
            {
                { nombreParametro, valor.ToString() }
            };

            // Obtener datos con el par?metro especificado
            var jsonDatos = await _affinityCliente.ObtenerCatalogoAsync(nombreCatalogo, parametros, cancellationToken);

            var claveCatalogo = $"affinity:catalogos:{nombreCatalogo}:{nombreParametro}={valor}";
            
            await _cache.GuardarAsync(claveCatalogo, jsonDatos, expiracion, cancellationToken);

            catalogosActualizados.Add($"{nombreCatalogo}:{nombreParametro}={valor}");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al precargar cat?logo con par?metro",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo },
                    { "Parametro", config.EnviarComo ?? string.Empty },
                    { "Valor", valor.ToString() }
                });
        }
    }

    /// <summary>
    /// Precarga un cat?logo con m?ltiples par?metros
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
            // 1. Obtener valores de cada par?metro desde sus cat?logos origen
            var listaDeValores = new List<List<(string parametro, string valor)>>();

            foreach (var parametro in config.Parametros!)
            {
                var valores = await ObtenerValoresDeParametroAsync(parametro, cancellationToken);
                
                if (valores.Count == 0)
                {
                    return; // No hay datos, no precargar
                }

                listaDeValores.Add(valores);
            }

            // 2. Generar producto cartesiano (todas las combinaciones)
            var combinaciones = GenerarCombinaciones(listaDeValores);

            // 3. Precargar cada combinaci?n
            foreach (var combo in combinaciones)
            {
                await PrecargarConCombinacionAsync(
                    nombreCatalogo,
                    combo,
                    expiracion,
                    catalogosActualizados,
                    cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al precargar cat?logo multi-par?metro",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo }
                });
        }
    }

    /// <summary>
    /// Obtiene valores de un par?metro desde su cat?logo origen
    /// </summary>
    private async Task<List<(string parametro, string valor)>> ObtenerValoresDeParametroAsync(
        ParametroConfig parametro,
        CancellationToken cancellationToken)
    {
        var valores = new List<(string parametro, string valor)>();

        try
        {
            // Obtener cat?logo origen desde Redis
            var claveOrigen = $"affinity:catalogos:{parametro.UsarDataDe}";
            var jsonOrigen = await _cache.ObtenerRawAsync(claveOrigen, cancellationToken);

            if (string.IsNullOrEmpty(jsonOrigen))
            {
                return valores;
            }

            // Parsear JSON
            var datosOrigen = JsonSerializer.Deserialize<JsonElement>(jsonOrigen);

            if (datosOrigen.ValueKind != JsonValueKind.Array)
            {
                return valores;
            }

            // Extraer valores de la propiedad especificada
            // Obtener config del cat?logo origen para aplicar filtros din?micamente
            if (!_catalogosConfig.TryGetValue(parametro.UsarDataDe, out var configOrigen))
            {
                configOrigen = new CatalogoConfig();
            }
            
            foreach (var elemento in datosOrigen.EnumerateArray())
            {
                // Aplicar filtros din?micamente seg?n configuraci?n del cat?logo origen
                if (!DebeIncluirItemEnPrecarga(configOrigen, elemento))
                    continue;

                if (!elemento.TryGetProperty(parametro.ExtraerPropiedad, out var valorProperty))
                    continue;

                var valor = ExtraerValorComoString(valorProperty);
                if (valor != null)
                {
                    valores.Add((parametro.EnviarComo, valor));
                }
            }

            return valores;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener valores de par?metro desde origen",
                ex,
                new Dictionary<string, string>
                {
                    { "Origen", parametro.UsarDataDe ?? string.Empty }
                });
            return valores;
        }
    }

    /// <summary>
    /// Genera producto cartesiano de listas de valores
    /// Ejemplo: [[A,B], [1,2]] ? [[A,1], [A,2], [B,1], [B,2]]
    /// </summary>
    private static List<Dictionary<string, string>> GenerarCombinaciones(
        List<List<(string parametro, string valor)>> listaDeValores)
    {
        var resultado = new List<Dictionary<string, string>>();

        if (listaDeValores.Count == 0)
        {
            return resultado;
        }

        // Inicializar con la primera lista
        foreach (var (parametro, valor) in listaDeValores[0])
        {
            resultado.Add(new Dictionary<string, string> { { parametro, valor } });
        }

        // Combinar con las dem?s listas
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
    /// Precarga una combinaci?n espec?fica de par?metros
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
            // Obtener datos con la combinaci?n de par?metros
            var jsonDatos = await _affinityCliente.ObtenerCatalogoAsync(nombreCatalogo, parametros, cancellationToken);

            // Construir clave de Redis con par?metros ordenados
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
            _loggerEventGrid.Error(
                "Error al precargar cat?logo con par?metros",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveCatalogo, nombreCatalogo },
                    { "Parametros", paramsInfo }
                });
        }
    }
}
