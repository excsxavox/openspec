using System.Dynamic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;

namespace Reportes.Aplicacion.Servicios;

/// <summary>
/// Servicio reutilizable para procesar columnas dinámicas desde campos JSON (DESCRIPCION_JSON).
/// Extrae todas las claves únicas del JSON de todos los registros y las agrega como columnas dinámicas.
/// 
/// Ejemplo:
/// Si el JSON tiene {"zona": "ZONA 2", "sucursal": "QUITO", "agencia": "AG. GRANADOS - QUITO"},
/// se crearán columnas dinámicas: Zona, Sucursal, Agencia
/// 
/// Si el JSON tiene {"pais": "ECUADOR", "region": "SIERRA", "provincia": "PICHINCHA", "ciudad": "QUITO"},
/// se crearán columnas dinámicas: Pais, Region, Provincia, Ciudad
/// </summary>
public class ProcesarColumnasDinamicasService
{
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Propiedades que deben ir ANTES de las columnas dinámicas (hasta NombreVendedor)
    /// </summary>
    private static readonly HashSet<string> PropiedadesAntesDinamicas = new(StringComparer.OrdinalIgnoreCase)
    {
        "ResponsableCancelacion",
        "Sponsor",
        "CmpNombreGrupoProducto",
        "CmpProducto",
        "CmpPlanProducto",
        "NumeroCertificado",
        "IdentificacionTitular",
        "NombreTitular",
        "FechaVenta",
        "CuotasCobradas",
        "IdentificacionVendedor",
        "NombreVendedor"
    };

    /// <summary>
    /// Inicializa el servicio con el logger de Event Grid
    /// </summary>
    public ProcesarColumnasDinamicasService(ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Procesa una lista de objetos y extrae columnas dinámicas desde un campo JSON especificado.
    /// Retorna una lista de objetos dinámicos (ExpandoObject) que incluyen las propiedades originales
    /// más las propiedades dinámicas extraídas del JSON.
    /// Las propiedades marcadas con [ExcelColumn(Hidden = true)] se omiten automáticamente.
    /// Las claves del JSON que coinciden con nombres de propiedades del DTO no se duplican como columnas dinámicas,
    /// de modo que el orden en Excel respeta <c>ExcelColumn.Order</c> (p. ej. Grupo Producto antes que Producto).
    /// </summary>
    /// <typeparam name="T">Tipo del DTO original</typeparam>
    /// <param name="datos">Lista de DTOs con un campo DescripcionJson</param>
    /// <param name="nombreCampoJson">Nombre de la propiedad que contiene el JSON (por defecto "DescripcionJson")</param>
    /// <returns>Lista de objetos dinámicos con propiedades originales + propiedades dinámicas del JSON</returns>
    public List<ExpandoObject> ProcesarConColumnasDinamicas<T>(
        List<T> datos,
        string nombreCampoJson = "DescripcionJson")
    {
        if (datos == null || datos.Count == 0)
        {
            return new List<ExpandoObject>();
        }

        // Paso 1: Extraer todas las claves únicas de todos los JSONs manteniendo el orden original
        var todasLasClavesOrdenadas = ExtraerTodasLasClavesJsonOrdenadas(datos, nombreCampoJson);
        // Evitar duplicar columnas: si el JSON repite nombres de propiedades del DTO (p. ej. Producto),
        // ExpandoObject conservaría la posición del primer insert; las estáticas con ExcelColumn.Order quedarían desordenadas.
        todasLasClavesOrdenadas = ExcluirClavesJsonQueColisionanConPropiedadesDelDto<T>(todasLasClavesOrdenadas, nombreCampoJson);

        if (todasLasClavesOrdenadas.Count == 0)
        {
            // Si no hay claves dinámicas, convertir a ExpandoObject manteniendo solo las propiedades originales
            return ConvertirAExpandoObject(datos, nombreCampoJson);
        }

        // Paso 2: Convertir cada objeto a ExpandoObject agregando las propiedades dinámicas
        var resultado = new List<ExpandoObject>();

        foreach (var item in datos)
        {
            var objetoDinamico = CrearObjetoDinamico(item, nombreCampoJson, todasLasClavesOrdenadas);
            resultado.Add(objetoDinamico);
        }

        return resultado;
    }

    /// <summary>
    /// Extrae todas las claves únicas de todos los JSONs en la lista de datos, manteniendo el orden original del JSON.
    /// Usa el primer JSON encontrado como referencia para el orden, y agrega claves nuevas al final si aparecen en otros JSONs.
    /// </summary>
    private List<string> ExtraerTodasLasClavesJsonOrdenadas<T>(List<T> datos, string nombreCampoJson)
    {
        var clavesOrdenadas = new List<string>();
        var clavesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var tipo = typeof(T);
        var propiedadJson = tipo.GetProperty(nombreCampoJson, BindingFlags.Public | BindingFlags.Instance);

        if (propiedadJson == null)
        {
            return clavesOrdenadas;
        }

        foreach (var item in datos)
        {
            var valorJson = propiedadJson.GetValue(item) as string;
            if (string.IsNullOrWhiteSpace(valorJson))
            {
                continue;
            }

            var clavesDelJson = ExtraerClavesDeJsonOrdenadas(valorJson, _loggerEventGrid);
            var clavesNuevas = clavesDelJson.Where(clave => !clavesVistas.Contains(clave)).ToList();
            foreach (var clave in clavesNuevas)
            {
                clavesOrdenadas.Add(clave);
                clavesVistas.Add(clave);
            }
        }

        return clavesOrdenadas;
    }

    /// <summary>
    /// Quita claves del JSON cuyo nombre (o su PascalCase) coincide con una propiedad pública del DTO,
    /// salvo el campo que contiene el propio JSON, para no crear columnas duplicadas ni desordenar el Excel.
    /// </summary>
    private static List<string> ExcluirClavesJsonQueColisionanConPropiedadesDelDto<T>(
        List<string> clavesOrdenadas,
        string nombreCampoJson)
    {
        var nombresPropiedades = typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetIndexParameters().Length == 0)
            .Where(p => !string.Equals(p.Name, nombreCampoJson, StringComparison.OrdinalIgnoreCase))
            .Select(p => p.Name)
            .ToList();

        return clavesOrdenadas
            .Where(clave => !ColisionaClaveJsonConPropiedadDelDto(clave, nombresPropiedades))
            .ToList();
    }

    private static bool ColisionaClaveJsonConPropiedadDelDto(string claveJson, List<string> nombresPropiedades)
    {
        foreach (var nombreProp in nombresPropiedades)
        {
            if (string.Equals(claveJson, nombreProp, StringComparison.OrdinalIgnoreCase))
                return true;

            var pascal = ConvertirAPascalCase(claveJson);
            if (string.Equals(pascal, nombreProp, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Extrae las claves de un JSON string manteniendo el orden original de aparición
    /// </summary>
    private static List<string> ExtraerClavesDeJsonOrdenadas(string jsonString, ILoggerPort logger)
    {
        var claves = new List<string>();

        try
        {
            var trimmed = jsonString.Trim();
            if (!trimmed.StartsWith('{'))
            {
                return claves;
            }

            using var doc = JsonDocument.Parse(jsonString);
            var root = doc.RootElement;

            foreach (var propiedad in root.EnumerateObject())
            {
                claves.Add(propiedad.Name);
            }
        }
        catch (JsonException ex)
        {
            logger.Error($"Error al parsear JSON para extraer claves: {jsonString}", ex);
        }
        catch (Exception ex)
        {
            logger.Error($"Error inesperado al extraer claves del JSON: {jsonString}", ex);
        }

        return claves;
    }

    /// <summary>
    /// Crea un ExpandoObject a partir de un objeto original, agregando las propiedades dinámicas del JSON
    /// en el orden correcto: propiedades originales hasta NombreVendedor, luego columnas dinámicas (en el orden del JSON), luego el resto.
    /// Si hay propiedades con ExcelColumnAttribute.Order = 0 (o el Order mínimo), primero columnas dinámicas, luego propiedades estáticas ordenadas.
    /// Las propiedades marcadas con [ExcelColumn(Hidden = true)] se omiten automáticamente.
    /// </summary>
    private ExpandoObject CrearObjetoDinamico<T>(T item, string nombreCampoJson, List<string> todasLasClavesOrdenadas)
    {
        var objetoDinamico = new ExpandoObject();
        var diccionario = (IDictionary<string, object?>)objetoDinamico;

        var tipo = typeof(T);
        var propiedades = tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        // Verificar dinámicamente si hay propiedades con Order definido usando PropertyInfo
        // Si las hay Y hay columnas dinámicas para procesar, usar el flujo especial: columnas dinámicas primero, luego estáticas ordenadas
        var propiedadesValidas = propiedades
            .Where(p => !DebeOmitirPropiedad(p, nombreCampoJson))
            .ToList();

        // Verificar si hay propiedades con Order definido (cualquier Order >= 0)
        var tienePropiedadesConOrder = propiedadesValidas
            .Any(p =>
            {
                var atributo = p.GetCustomAttribute<ExcelColumnAttribute>();
                return atributo != null;
            });

        // Verificar si hay columnas dinámicas para procesar
        var tieneColumnasDinamicas = todasLasClavesOrdenadas != null && todasLasClavesOrdenadas.Count > 0;

        if (tienePropiedadesConOrder && tieneColumnasDinamicas)
        {
            // Separar propiedades con Order = 0 (deben ir antes de columnas dinámicas) y Order > 0
            var propiedadesConAtributos = propiedadesValidas
                .Select(p => new { Propiedad = p, Atributo = p.GetCustomAttribute<ExcelColumnAttribute>() })
                .Where(x => x.Atributo != null)
                .ToList();

            var propiedadesConOrderCero = propiedadesConAtributos
                .Where(x => x.Atributo!.Order == 0)
                .Select(x => x.Propiedad)
                .ToList();

            var propiedadesConOrderMayorCero = propiedadesConAtributos
                .Where(x => x.Atributo!.Order > 0)
                .Select(x => x.Propiedad)
                .ToList();

            // 1. Primero agregar propiedades con Order = 0
            AgregarPropiedadesConOrderEspecifico(diccionario, propiedadesConOrderCero, item);
            
            // 2. Luego agregar columnas dinámicas del JSON
            AgregarPropiedadesDinamicasDelJson(diccionario, tipo, item, nombreCampoJson, todasLasClavesOrdenadas, _loggerEventGrid);
            
            // 3. Finalmente agregar propiedades con Order > 0 ordenadas
            AgregarPropiedadesConOrderEspecifico(diccionario, propiedadesConOrderMayorCero, item);
        }
        else
        {
            // Orden original para otros reportes
            AgregarPropiedadesAntesDinamicas(diccionario, propiedades, item, nombreCampoJson);
            AgregarPropiedadesDinamicasDelJson(diccionario, tipo, item, nombreCampoJson, todasLasClavesOrdenadas, _loggerEventGrid);
            AgregarPropiedadesDespuesDinamicas(diccionario, propiedades, item, nombreCampoJson);
        }

        return objetoDinamico;
    }

    /// <summary>
    /// Agrega propiedades con un Order específico, ordenadas por Order y luego por orden de declaración en el DTO.
    /// Usa el orden en que las propiedades fueron declaradas en la clase como orden secundario.
    /// </summary>
    private static void AgregarPropiedadesConOrderEspecifico<T>(
        IDictionary<string, object?> diccionario,
        List<PropertyInfo> propiedades,
        T item)
    {
        var tipo = typeof(T);
        // Obtener todas las propiedades del tipo en el orden de declaración
        var todasLasPropiedades = tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        
        // Crear un diccionario con el índice de cada propiedad según su orden de declaración
        var indicePorPropiedad = todasLasPropiedades
            .Select((p, index) => new { Propiedad = p, Indice = index })
            .ToDictionary(x => x.Propiedad.Name, x => x.Indice, StringComparer.OrdinalIgnoreCase);
        
        propiedades
            .Select(p =>
            {
                var atributo = p.GetCustomAttribute<ExcelColumnAttribute>();
                var order = atributo?.Order ?? int.MaxValue;
                
                // Usar el índice de declaración como orden secundario
                // Si la propiedad no está en el diccionario (no debería pasar), usar un valor alto
                var indiceDeclaracion = indicePorPropiedad.TryGetValue(p.Name, out var indice)
                    ? indice
                    : int.MaxValue;
                
                return new
                {
                    Propiedad = p,
                    Atributo = atributo,
                    Order = order,
                    IndiceDeclaracion = indiceDeclaracion
                };
            })
            .OrderBy(x => x.Order)
            .ThenBy(x => x.IndiceDeclaracion) // Ordenar por orden de declaración en el DTO
            .ToList()
            .ForEach(prop =>
            {
                var valor = prop.Propiedad.GetValue(item);
                diccionario[prop.Propiedad.Name] = valor ?? (prop.Propiedad.PropertyType == typeof(string) ? string.Empty : GetDefaultValue(prop.Propiedad.PropertyType));
            });
    }

    /// <summary>
    /// Obtiene el valor por defecto para un tipo
    /// </summary>
    private static object? GetDefaultValue(Type type)
    {
        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }

    /// <summary>
    /// Agrega las propiedades que deben ir ANTES de las columnas dinámicas (hasta NombreVendedor)
    /// Las propiedades marcadas con [ExcelColumn(Hidden = true)] se omiten automáticamente.
    /// </summary>
    private static void AgregarPropiedadesAntesDinamicas<T>(
        IDictionary<string, object?> diccionario,
        PropertyInfo[] propiedades,
        T item,
        string nombreCampoJson)
    {
        propiedades
            .Where(p => !DebeOmitirPropiedad(p, nombreCampoJson) && PropiedadesAntesDinamicas.Contains(p.Name))
            .ToList()
            .ForEach(propiedad =>
            {
                var valor = propiedad.GetValue(item);
                diccionario[propiedad.Name] = valor ?? string.Empty;
            });
    }

    /// <summary>
    /// Determina si una propiedad debe ser omitida (es el campo JSON o tiene [ExcelColumn(Hidden = true)])
    /// </summary>
    private static bool DebeOmitirPropiedad(PropertyInfo propiedad, string nombreCampoJson)
    {
        // Omitir el campo JSON
        if (propiedad.Name.Equals(nombreCampoJson, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Omitir propiedades marcadas con Hidden = true
        var atributo = propiedad.GetCustomAttribute<ExcelColumnAttribute>();
        if (atributo != null && atributo.Hidden)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Agrega las propiedades dinámicas extraídas del JSON (DESPUÉS de NombreVendedor)
    /// </summary>
    private static void AgregarPropiedadesDinamicasDelJson<T>(
        IDictionary<string, object?> diccionario,
        Type tipo,
        T item,
        string nombreCampoJson,
        List<string>? todasLasClavesOrdenadas,
        ILoggerPort logger)
    {
        if (todasLasClavesOrdenadas == null || todasLasClavesOrdenadas.Count == 0)
        {
            return;
        }

        var propiedadJson = tipo.GetProperty(nombreCampoJson, BindingFlags.Public | BindingFlags.Instance);
        if (propiedadJson == null)
        {
            return;
        }

        var valorJson = propiedadJson.GetValue(item) as string;
        if (string.IsNullOrWhiteSpace(valorJson))
        {
            AgregarClavesVacias(diccionario, todasLasClavesOrdenadas);
            return;
        }

        var valoresJson = ExtraerValoresDeJson(valorJson, logger);
        AgregarClavesConValores(diccionario, valoresJson, todasLasClavesOrdenadas);
    }

    /// <summary>
    /// Agrega todas las claves como vacías cuando no hay JSON
    /// </summary>
    private static void AgregarClavesVacias(
        IDictionary<string, object?> diccionario,
        List<string> todasLasClavesOrdenadas)
    {
        foreach (var clave in todasLasClavesOrdenadas)
        {
            var clavePascalCase = ConvertirAPascalCase(clave);
            diccionario[clavePascalCase] = string.Empty;
        }
    }

    /// <summary>
    /// Agrega las claves con sus valores del JSON, o como vacías si no existen en este registro
    /// </summary>
    private static void AgregarClavesConValores(
        IDictionary<string, object?> diccionario,
        Dictionary<string, object?> valoresJson,
        List<string> todasLasClavesOrdenadas)
    {
        foreach (var clave in todasLasClavesOrdenadas)
        {
            var clavePascalCase = ConvertirAPascalCase(clave);
            var valor = ObtenerValorJsonCaseInsensitive(valoresJson, clave);
            diccionario[clavePascalCase] = valor ?? string.Empty;
        }
    }

    /// <summary>
    /// Obtiene un valor del diccionario JSON usando búsqueda case-insensitive
    /// </summary>
    private static object? ObtenerValorJsonCaseInsensitive(
        Dictionary<string, object?> valoresJson,
        string clave)
    {
        var claveEncontrada = valoresJson.Keys.FirstOrDefault(k =>
            string.Equals(k, clave, StringComparison.OrdinalIgnoreCase));

        if (claveEncontrada == null)
        {
            return null;
        }

        valoresJson.TryGetValue(claveEncontrada, out var valor);
        return valor;
    }

    /// <summary>
    /// Agrega las propiedades que van DESPUÉS de las columnas dinámicas
    /// Las propiedades marcadas con [ExcelColumn(Hidden = true)] se omiten automáticamente.
    /// </summary>
    private static void AgregarPropiedadesDespuesDinamicas<T>(
        IDictionary<string, object?> diccionario,
        PropertyInfo[] propiedades,
        T item,
        string nombreCampoJson)
    {
        propiedades
            .Where(p => !DebeOmitirPropiedadDespues(p, nombreCampoJson))
            .ToList()
            .ForEach(propiedad =>
            {
                var valor = propiedad.GetValue(item);
                diccionario[propiedad.Name] = valor ?? string.Empty;
            });
    }

    /// <summary>
    /// Determina si una propiedad debe ser omitida en el paso "después" (es el campo JSON, tiene Hidden = true, o ya fue agregada antes)
    /// </summary>
    private static bool DebeOmitirPropiedadDespues(PropertyInfo propiedad, string nombreCampoJson)
    {
        return DebeOmitirPropiedad(propiedad, nombreCampoJson) ||
               PropiedadesAntesDinamicas.Contains(propiedad.Name);
    }

    /// <summary>
    /// Extrae los valores de un JSON string como diccionario
    /// </summary>
    private static Dictionary<string, object?> ExtraerValoresDeJson(string jsonString, ILoggerPort logger)
    {
        var valores = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var trimmed = jsonString.Trim();
            if (!trimmed.StartsWith('{'))
            {
                return valores;
            }

            using var doc = JsonDocument.Parse(jsonString);
            var root = doc.RootElement;

            foreach (var propiedad in root.EnumerateObject())
            {
                var nombreCampo = propiedad.Name;
                var valor = propiedad.Value;

                // Convertir el valor según su tipo
                object? valorConvertido = valor.ValueKind switch
                {
                    JsonValueKind.String => valor.GetString(),
                    JsonValueKind.Number => valor.TryGetInt32(out var intVal) ? intVal : (object)valor.GetDouble(),
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    JsonValueKind.Null => null,
                    _ => valor.GetRawText() // Para arrays u objetos anidados, mantener como string
                };

                valores[nombreCampo] = valorConvertido;
            }
        }
        catch (JsonException ex)
        {
            logger.Error($"Error al parsear JSON para extraer valores: {jsonString}", ex);
        }
        catch (Exception ex)
        {
            logger.Error($"Error inesperado al extraer valores del JSON: {jsonString}", ex);
        }

        return valores;
    }

    /// <summary>
    /// Convierte una lista de objetos a ExpandoObject sin procesar JSON (fallback cuando no hay JSON)
    /// Las propiedades marcadas con [ExcelColumn(Hidden = true)] se omiten automáticamente.
    /// </summary>
    private static List<ExpandoObject> ConvertirAExpandoObject<T>(List<T> datos, string nombreCampoJson)
    {
        var resultado = new List<ExpandoObject>();
        var tipo = typeof(T);
        var propiedades = tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var item in datos)
        {
            var objetoDinamico = new ExpandoObject();
            var diccionario = (IDictionary<string, object?>)objetoDinamico;

            foreach (var propiedad in propiedades)
            {
                // Omitir el campo JSON y propiedades marcadas con Hidden = true
                if (DebeOmitirPropiedad(propiedad, nombreCampoJson))
                {
                    continue;
                }

                var valor = propiedad.GetValue(item);
                diccionario[propiedad.Name] = valor ?? string.Empty;
            }

            resultado.Add(objetoDinamico);
        }

        return resultado;
    }

    /// <summary>
    /// Convierte una clave de JSON (en minúsculas o camelCase) a PascalCase para uso en nombres de columnas.
    /// Ejemplo: "zona" → "Zona", "sucursal" → "Sucursal", "agencia" → "Agencia"
    /// </summary>
    private static string ConvertirAPascalCase(string clave)
    {
        if (string.IsNullOrWhiteSpace(clave))
        {
            return clave;
        }

        // Si ya está en PascalCase (primera letra mayúscula), retornar tal cual
        if (char.IsUpper(clave[0]))
        {
            return clave;
        }

        // Convertir primera letra a mayúscula y el resto a minúsculas
        return char.ToUpperInvariant(clave[0]) + (clave.Length > 1 ? clave.Substring(1).ToLowerInvariant() : string.Empty);
    }
}
