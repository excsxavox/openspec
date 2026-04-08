using System.Linq;
using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Helper para procesar filtros dinámicos de zonificación sobre ID_JSON.
/// Las claves que envía el front (sucursal, agencia, provincia, ciudad, etc.) se aplican tal cual al JSON.
/// Solo <c>region</c> y <c>zona</c> son equivalentes para el LIKE: si el filtro es uno, también se busca el otro
/// con los mismos ids (ej. JSON {"zona":"11",...} o {"region":"144",...}).
/// </summary>
public static class FiltrosDinamicosHelper
{
    private const string ClaveJsonRegion = "región";
    private const string ClaveJsonZona = "zona";

    /// <summary>
    /// Clave del filtro sucursal en el JSON de Fabric (variantes zona/sucursal, zona_sucursal, zonasucursal se mapean a esta clave).
    /// </summary>
    private const string ClaveFiltroSucursal = "sucursal";

    /// <summary>
    /// Mapea los nombres de filtros del frontend a las claves en el JSON de Fabric.
    /// Retorna null si el filtro no debe aplicarse (exclusiones explícitas o entrada vacía).
    /// La tupla es (clave principal en JSON, clave secundaria opcional); se generan patrones LIKE
    /// por cada componente no vacío (p. ej. zona/sucursal → sucursal y zonaSucursal).
    /// </summary>
    /// <param name="nombreFiltro">Nombre del filtro (puede ser null o vacío).</param>
    /// <returns>Tupla (clave JSON, clave JSON adicional opcional), o null si no aplica.</returns>
    public static Tuple<string?, string?>? MapearNombreFiltro(string? nombreFiltro)
    {
        if (string.IsNullOrWhiteSpace(nombreFiltro))
            return null;

        var claveNormalizada = nombreFiltro.Trim().ToLowerInvariant();

        return claveNormalizada switch
        {
            "filtrosnombres" => null, // NO es un filtro de base de datos, solo presentacional
            "seleccionadotodos" => null, // NO es un filtro de BD; el frontend indica filtros en "todos"
            "grupoproducto" => null, // Filtro propio por ID_GRUPO_PRODUCTO; no usar ID_JSON
            "zona/sucursal" => Tuple.Create<string?, string?>(ClaveFiltroSucursal, "zonaSucursal"),
            "zona_sucursal" => Tuple.Create<string?, string?>(ClaveFiltroSucursal, null),
            "zonasucursal" => Tuple.Create<string?, string?>(ClaveFiltroSucursal, null),
            _ => Tuple.Create<string?, string?>(claveNormalizada, null) // Dinámico (LIKE case-insensitive en SQL Server)
        };
    }

    /// <summary>
    /// Escapa caracteres especiales para el patrón LIKE de SQL Server.
    /// Escapa: %, _, [, ], \
    /// </summary>
    public static string EscaparParaLike(string valor)
    {
        return valor
            .Replace("[", "[[]")
            .Replace("%", "[%]")
            .Replace("_", "[_]")
            .Replace("\\", "[\\]");
    }

    /// <summary>
    /// Procesa un filtro dinámico y retorna el patrón LIKE para aplicar en la consulta.
    /// Retorna null si el filtro no debe aplicarse.
    /// NOTA: Este método mantiene compatibilidad hacia atrás. Para soportar múltiples valores en arrays,
    /// use ProcesarFiltroMultiplesValores().
    /// </summary>
    public static string? ProcesarFiltro(
        KeyValuePair<string, JsonElement> filtro,
        ILogger? logger = null)
    {
        var patrones = ProcesarFiltroMultiplesValores(filtro, logger);
        return patrones?.FirstOrDefault();
    }

    /// <summary>
    /// Procesa un filtro dinámico y retorna una lista de patrones LIKE para aplicar en la consulta.
    /// Soporta múltiples valores cuando el filtro viene como array.
    /// Retorna null o lista vacía si el filtro no debe aplicarse.
    /// </summary>
    public static List<string>? ProcesarFiltroMultiplesValores(
        KeyValuePair<string, JsonElement> filtro,
        ILogger? logger = null)
    {
        if (!ValidarFiltroBasico(filtro))
            return null;

        var key = filtro.Key.Trim();
        var valores = ExtraerValoresFiltro(filtro.Value, key, logger);
        if (valores == null || valores.Count == 0)
            return null;

        var mapeo = MapearNombreFiltro(key);
        if (mapeo == null || EsMapeoSinClavesUtil(mapeo))
        {
            LogWarningFiltroNoAplica(logger, key);
            return null;
        }

        var patrones = ConstruirPatronesDesdeMapeo(mapeo, valores, logger, key);
        return patrones.Count > 0 ? patrones : null;
    }

    /// <summary>
    /// Indica si la tupla de mapeo no tiene ninguna clave JSON utilizable para LIKE.
    /// </summary>
    private static bool EsMapeoSinClavesUtil(Tuple<string?, string?> mapeo) =>
        string.IsNullOrWhiteSpace(mapeo.Item1) && string.IsNullOrWhiteSpace(mapeo.Item2);

    /// <summary>
    /// Genera la lista de patrones LIKE según el mapeo (alias región/zona o tupla genérica).
    /// </summary>
    private static List<string> ConstruirPatronesDesdeMapeo(
        Tuple<string?, string?> mapeo,
        List<string> valores,
        ILogger? logger,
        string key)
    {
        var clavePrincipal = mapeo.Item1;
        var claveSecundaria = mapeo.Item2;
        var tienePrincipal = !string.IsNullOrWhiteSpace(clavePrincipal);
        var tieneSecundaria = !string.IsNullOrWhiteSpace(claveSecundaria);

        if (tienePrincipal && EsParAliasRegionZona(clavePrincipal!))
            return ConstruirPatronesPrincipalEsAliasRegionZona(clavePrincipal!, claveSecundaria, tieneSecundaria, valores, logger, key);

        if (tieneSecundaria && EsParAliasRegionZona(claveSecundaria!))
            return ConstruirPatronesSecundariaEsAliasRegionZona(clavePrincipal, claveSecundaria!, tienePrincipal, valores, logger, key);

        return valores
            .SelectMany(valor => ConstruirPatronesLike(mapeo, valor, logger, key))
            .ToList();
    }

    /// <summary>
    /// Patrones cuando la clave principal es región o zona (incluye alias y clave secundaria opcional).
    /// </summary>
    private static List<string> ConstruirPatronesPrincipalEsAliasRegionZona(
        string clavePrincipal,
        string? claveSecundaria,
        bool tieneSecundaria,
        List<string> valores,
        ILogger? logger,
        string key)
    {
        var claveAlias = ClaveAliasRegionZona(clavePrincipal);
        var patrones = new List<string>();
        foreach (var valor in valores)
        {
            patrones.AddRange(ConstruirPatronesLikeParaClave(clavePrincipal, valor, logger, key));
            patrones.AddRange(ConstruirPatronesLikeParaClave(claveAlias, valor, logger, key));
            if (tieneSecundaria)
                patrones.AddRange(ConstruirPatronesLikeParaClave(claveSecundaria!, valor, logger, key));
        }

        return patrones;
    }

    /// <summary>
    /// Patrones cuando la clave secundaria es región o zona (clave principal opcional).
    /// </summary>
    private static List<string> ConstruirPatronesSecundariaEsAliasRegionZona(
        string? clavePrincipal,
        string claveSecundaria,
        bool tienePrincipal,
        List<string> valores,
        ILogger? logger,
        string key)
    {
        var claveAlias = ClaveAliasRegionZona(claveSecundaria);
        var patrones = new List<string>();
        foreach (var valor in valores)
        {
            if (tienePrincipal)
                patrones.AddRange(ConstruirPatronesLikeParaClave(clavePrincipal!, valor, logger, key));
            patrones.AddRange(ConstruirPatronesLikeParaClave(claveSecundaria, valor, logger, key));
            patrones.AddRange(ConstruirPatronesLikeParaClave(claveAlias, valor, logger, key));
        }

        return patrones;
    }

    private static bool EsParAliasRegionZona(string keyMapeado) =>
        string.Equals(keyMapeado, ClaveJsonRegion, StringComparison.OrdinalIgnoreCase)
        || string.Equals(keyMapeado, ClaveJsonZona, StringComparison.OrdinalIgnoreCase);

    private static string ClaveAliasRegionZona(string keyMapeado) =>
        string.Equals(keyMapeado, ClaveJsonRegion, StringComparison.OrdinalIgnoreCase)
            ? ClaveJsonZona
            : ClaveJsonRegion;

    private static bool ValidarFiltroBasico(KeyValuePair<string, JsonElement> filtro)
    {
        return !string.IsNullOrWhiteSpace(filtro.Key) && filtro.Value.ValueKind != JsonValueKind.Null;
    }

    /// <summary>
    /// Extrae todos los valores válidos de un JsonElement.
    /// Si es un array, retorna todos los valores. Si es un valor único, retorna una lista con un solo elemento.
    /// </summary>
    private static List<string>? ExtraerValoresFiltro(JsonElement jsonElement, string key, ILogger? logger)
    {
        try
        {
            return jsonElement.ValueKind switch
            {
                JsonValueKind.String => new List<string> { jsonElement.GetString()! },
                JsonValueKind.Number => new List<string> { jsonElement.GetInt32().ToString() },
                JsonValueKind.Array => ExtraerValoresDeArray(jsonElement),
                _ => null
            };
        }
        catch (Exception ex)
        {
            if (logger != null && logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(ex, "Error al procesar filtro dinámico {Key}: {Error}", key, ex.Message);
            }
            return null;
        }
    }

    /// <summary>
    /// Extrae todos los valores válidos de un array JSON.
    /// Procesa todos los elementos del array, no solo el primero.
    /// </summary>
    private static List<string>? ExtraerValoresDeArray(JsonElement arrayElement)
    {
        if (arrayElement.GetArrayLength() == 0)
            return null;

        var valores = arrayElement.EnumerateArray()
            .Select(element => element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Number => element.GetInt32().ToString(),
                _ => null
            })
            .OfType<string>()
            .Where(valor => !string.IsNullOrWhiteSpace(valor))
            .ToList();

        return valores.Count > 0 ? valores : null;
    }

    private static void LogWarningFiltroNoAplica(ILogger? logger, string key)
    {
        if (logger != null && logger.IsEnabled(LogLevel.Warning))
        {
            logger.LogWarning("Filtro '{Key}' no se aplicará porque no existe en el JSON de Fabric", key);
        }
    }

    /// <summary>
    /// Construye patrones LIKE para cada clave JSON de la tupla de mapeo que no sea null ni vacía.
    /// </summary>
    private static List<string> ConstruirPatronesLike(Tuple<string?, string?> mapeo, string value, ILogger? logger, string originalKey)
    {
        var list = new List<string>();
        if (!string.IsNullOrWhiteSpace(mapeo.Item1))
            list.AddRange(ConstruirPatronesLikeParaClave(mapeo.Item1, value, logger, originalKey));
        if (!string.IsNullOrWhiteSpace(mapeo.Item2))
            list.AddRange(ConstruirPatronesLikeParaClave(mapeo.Item2, value, logger, originalKey));
        return list;
    }

    private static List<string> ConstruirPatronesLikeParaClave(string keyMapeado, string value, ILogger? logger, string originalKey)
    {
        var valorLimpio = value.Trim().Trim('"').Trim();
        var valorEscapado = EscaparParaLike(valorLimpio);

        // Primero el formato legible en Fabric/JSON: espacio tras ':' y valor entre comillas ("region": "142").
        const string cierreObjetoJson = "}%";
        var list = new List<string>
        {
            $"%\"{keyMapeado}\": \"{valorEscapado}\"%",
            $"%\"{keyMapeado}\": \"{valorEscapado}\",%",
            $"%\"{keyMapeado}\": \"{valorEscapado}\"" + cierreObjetoJson,
            $"%\"{keyMapeado}\":%\"{valorEscapado}\"%",
            $"%\"{keyMapeado}\": {valorEscapado},%",
            $"%\"{keyMapeado}\":{valorEscapado},%",
            $"%\"{keyMapeado}\": " + valorEscapado + cierreObjetoJson,
            "%\"" + keyMapeado + "\":" + valorEscapado + cierreObjetoJson
        };

        if (logger != null && logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Aplicando filtro dinámico: Key='{OriginalKey}' (Mapeado='{MapeadoKey}'), Value='{Value}'",
                originalKey, keyMapeado, valorLimpio);
        }

        return list;
    }

    /// <summary>
    /// Aplica filtros dinámicos a una query IQueryable usando el campo IdJson.
    /// Soporta múltiples valores en arrays aplicando condiciones OR.
    /// </summary>
    /// <typeparam name="T">Tipo de entidad de la query</typeparam>
    /// <param name="query">Query a la que se aplicarán los filtros</param>
    /// <param name="filtrosDinamicos">Diccionario con los filtros dinámicos a aplicar</param>
    /// <param name="idJsonSelector">Expresión para acceder al campo IdJson de la entidad</param>
    /// <param name="logger">Logger opcional para logging</param>
    /// <param name="preferirLike">Si true, usa patrón LIKE en lugar de JSON_VALUE (recomendado para Microsoft Fabric por compatibilidad con TRY_CAST/ISJSON)</param>
    /// <returns>Query con los filtros aplicados</returns>
    public static IQueryable<T> AplicarFiltrosDinamicos<T>(
        IQueryable<T> query,
        Dictionary<string, JsonElement>? filtrosDinamicos,
        Expression<Func<T, string?>> idJsonSelector,
        ILogger? logger = null,
        bool preferirLike = false) where T : class
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return query;

        foreach (var filtro in filtrosDinamicos)
        {
            var patrones = ProcesarFiltroMultiplesValores(filtro, logger);
            if (patrones != null && patrones.Count > 0)
            {
                query = AplicarPatronesALaQuery(query, patrones, idJsonSelector, preferirLike);
            }
        }

        return query;
    }

    /// <summary>
    /// Aplica una lista de patrones LIKE a una query usando condiciones OR cuando hay múltiples patrones.
    /// </summary>
    /// <param name="preferirLike">Si true, usa LIKE en lugar de JSON_VALUE (compatibilidad con Microsoft Fabric).</param>
    private static IQueryable<T> AplicarPatronesALaQuery<T>(
        IQueryable<T> query,
        List<string> patrones,
        Expression<Func<T, string?>> idJsonSelector,
        bool preferirLike = false) where T : class
    {
        var param = idJsonSelector.Parameters[0];
        var body = idJsonSelector.Body;
        var notNullCheck = Expression.NotEqual(body, Expression.Constant(null, typeof(string)));

        string? keyMapeado = null;
        if (patrones.Count >= 1)
        {
            var parts = patrones[0].Split('"', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && patrones[0].StartsWith("%\""))
            {
                keyMapeado = parts[1];
            }
        }

        if (!preferirLike && !string.IsNullOrEmpty(keyMapeado))
        {
            var cleanValues = ExtraerValoresLimpios(patrones);
            if (cleanValues.Count > 0)
            {
                var jsonValueMethod = typeof(RelationalDbFunctionsExtensions).GetMethod("JsonValue", new[] { typeof(DbFunctions), typeof(string), typeof(string) });
                if (jsonValueMethod != null)
                {
                    return AplicarFiltroJsonValue(query, keyMapeado, cleanValues, param, body, notNullCheck, jsonValueMethod);
                }
            }
        }

        return FallbackAplicarPatronesLike(query, patrones, param, body, notNullCheck);
    }

    private static HashSet<string> ExtraerValoresLimpios(List<string> patrones)
    {
        var cleanValues = new HashSet<string>();
        foreach (var p in patrones)
        {
            int colonIdx = p.IndexOf(':');
            if (colonIdx > 0 && colonIdx < p.Length - 1)
            {
                string rightPart = p.Substring(colonIdx + 1).Trim('%', ' ', ',', '}');
                if (rightPart.StartsWith('"') && rightPart.EndsWith('"'))
                {
                    rightPart = rightPart.Substring(1, rightPart.Length - 2);
                }
                else if (rightPart.StartsWith("%\""))
                {
                    rightPart = rightPart.Substring(2).TrimEnd('%', '"');
                }
                if (!string.IsNullOrEmpty(rightPart))
                {
                    cleanValues.Add(rightPart);
                }
            }
        }
        return cleanValues;
    }

    private static IQueryable<T> AplicarFiltroJsonValue<T>(
        IQueryable<T> query,
        string keyMapeado,
        HashSet<string> cleanValues,
        ParameterExpression param,
        Expression body,
        Expression notNullCheck,
        System.Reflection.MethodInfo jsonValueMethod) where T : class
    {
        var efFunctions = Expression.Property(null, typeof(EF), "Functions");

        var pathExpression = Expression.Constant($"$.{keyMapeado}");
        var jsonValueCall = Expression.Call(jsonValueMethod, efFunctions, body, pathExpression);

        var expresionesOr = new List<Expression>(cleanValues.Count);
        foreach (var val in cleanValues)
        {
            expresionesOr.Add(Expression.Equal(jsonValueCall, Expression.Constant(val)));
        }

        var orExpression = BalancearArbolOr(expresionesOr, 0, expresionesOr.Count - 1);
        if (orExpression != null)
        {
            var combined = Expression.AndAlso(notNullCheck, orExpression);
            var lambda = Expression.Lambda<Func<T, bool>>(combined, param);
            return query.Where(lambda);
        }

        return query;
    }

    private static IQueryable<T> FallbackAplicarPatronesLike<T>(
        IQueryable<T> query,
        List<string> patrones,
        ParameterExpression param,
        Expression body,
        Expression notNullCheck) where T : class
    {
        var likeMethod = typeof(RelationalDbFunctionsExtensions).GetMethods().FirstOrDefault(m => m.Name == "Like" && m.GetParameters().Length == 3)
                      ?? typeof(DbFunctionsExtensions).GetMethods().FirstOrDefault(m => m.Name == "Like" && m.GetParameters().Length == 3);

        // Si por compatibilidad de versión de EF Core el método no se encuentra, devolver sin filtrar
        if (likeMethod == null)
            return query;

        var efFunctions = Expression.Property(null, typeof(EF), "Functions");

        if (patrones.Count == 1)
        {
            var likeCall = Expression.Call(likeMethod, efFunctions, body, Expression.Constant(patrones[0]));
            var combined = Expression.AndAlso(notNullCheck, likeCall);
            var lambda = Expression.Lambda<Func<T, bool>>(combined, param);
            return query.Where(lambda);
        }
        else
        {
            // Múltiples patrones: aplicar condición OR usando un árbol balanceado para evitar StackOverflow
            // en el compilador de queries de Entity Framework Core al tener docenas de expresiones (ej. 100 patrones).
            var expresionesLike = new List<Expression>(patrones.Count);
            foreach (var patron in patrones)
            {
                expresionesLike.Add(Expression.Call(likeMethod, efFunctions, body, Expression.Constant(patron)));
            }

            var orExpression = BalancearArbolOr(expresionesLike, 0, expresionesLike.Count - 1);

            if (orExpression != null)
            {
                var combined = Expression.AndAlso(notNullCheck, orExpression);
                var lambda = Expression.Lambda<Func<T, bool>>(combined, param);
                return query.Where(lambda);
            }
        }

        return query;
    }

    /// <summary>
    /// Construye un árbol balanceado de expresiones OR para evitar anidamiento profundo
    /// que causa StackOverflowException en EF Core al compilar el árbol.
    /// </summary>
    private static Expression BalancearArbolOr(List<Expression> expresiones, int inicio, int fin)
    {
        if (inicio == fin)
            return expresiones[inicio];

        if (inicio + 1 == fin)
            return Expression.OrElse(expresiones[inicio], expresiones[fin]);

        int mitad = inicio + (fin - inicio) / 2;
        var izq = BalancearArbolOr(expresiones, inicio, mitad);
        var der = BalancearArbolOr(expresiones, mitad + 1, fin);

        return Expression.OrElse(izq, der);
    }
}

