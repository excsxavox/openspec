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
/// Caso de uso para obtener catálogos dinámicos desde Redis/Affinity
/// </summary>
public class ObtenerCatalogoDinamicoCasoDeUso : IObtenerCatalogoDinamicoCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly ITransformadorParametrosServicio _transformadorParametros;
    private readonly IConstruccionClaveCacheServicio _construccionClaveCache;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;
    private readonly ILogger<ObtenerCatalogoDinamicoCasoDeUso> _logger;

    public ObtenerCatalogoDinamicoCasoDeUso(
        IServicioCache cache,
        IServicioAffinityCliente affinityCliente,
        ITransformadorParametrosServicio transformadorParametros,
        IConstruccionClaveCacheServicio construccionClaveCache,
        IOptions<AffinityEndpointsOptions> catalogosOptions,
        ILogger<ObtenerCatalogoDinamicoCasoDeUso> logger)
    {
        _cache = cache;
        _affinityCliente = affinityCliente;
        _transformadorParametros = transformadorParametros;
        _construccionClaveCache = construccionClaveCache;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
        _logger = logger;
    }

    public async Task<ObtenerCatalogoDinamicoResultado> EjecutarAsync(
        ObtenerCatalogoDinamicoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar que el catálogo esté configurado
            if (!_catalogosConfig.TryGetValue(request.TipoCatalogo, out var config))
            {
                return new ObtenerCatalogoDinamicoResultado(
                    Exitoso: false,
                    Mensaje: $"Tipo de catálogo no válido: {request.TipoCatalogo}",
                    CodigoError: "CATALOGO_NO_CONFIGURADO",
                    CodigoHttp: 400,
                    Errores: new List<string> { $"Los catálogos configurados son: {string.Join(", ", _catalogosConfig.Keys)}" }
                );
            }

            // Transformar parámetros según configuración
            var parametrosTransformados = _transformadorParametros.Transformar(request.Parametros, config);

            // Construir clave de Redis
            var claveRedis = _construccionClaveCache.Construir(request.TipoCatalogo, parametrosTransformados);

            // Intentar obtener desde Redis
            var jsonRaw = await _cache.ObtenerRawAsync(claveRedis, cancellationToken);

            // Verificar si Redis devolvió datos
            var redisTieneDatos = !string.IsNullOrEmpty(jsonRaw);
            var redisTieneArrayVacio = redisTieneDatos && (jsonRaw!.Trim() == "[]" || jsonRaw.Trim() == "null");

            // Si Redis tiene un array vacío, NO intentar obtener desde Affinity
            // Retornar directamente "No se encontraron resultados"
            if (redisTieneArrayVacio)
            {
                _logger.LogWarning("Redis contiene array vacío para {Catalogo}. Retornando 'No se encontraron resultados' sin consultar Affinity", 
                    request.TipoCatalogo);
                
                return new ObtenerCatalogoDinamicoResultado(
                    Exitoso: false,
                    Mensaje: "No se encontraron resultados",
                    CodigoError: "SIN_RESULTADOS",
                    CodigoHttp: 404,
                    Datos: null,
                    Errores: null
                );
            }

            // Si Redis no tiene datos (clave no existe), intentar obtener desde Affinity
            if (!redisTieneDatos)
            {
                var (resultadoAffinity, jsonRawAffinity) = await ObtenerDesdeAffinityYGuardarEnCacheAsync(
                    request.TipoCatalogo,
                    parametrosTransformados,
                    claveRedis,
                    cancellationToken);
                
                if (resultadoAffinity != null)
                    return resultadoAffinity;
                
                jsonRaw = jsonRawAffinity ?? await _cache.ObtenerRawAsync(claveRedis, cancellationToken);
            }

            // Parsear JSON
            var (datos, elementoJson) = ParsearJsonConHierarchyCode(jsonRaw, config, request.TipoCatalogo);

            // Aplicar filtro por classification_id si se especificó
            if (request.ClassificationId.HasValue && elementoJson.ValueKind == JsonValueKind.Array)
            {
                datos = AplicarFiltroClassificationId(elementoJson, request.ClassificationId.Value);
            }

            if (datos == null)
            {
                return new ObtenerCatalogoDinamicoResultado(
                    Exitoso: false,
                    Mensaje: "Error al procesar datos desde caché",
                    CodigoError: "ERROR_DESERIALIZACION",
                    CodigoHttp: 500
                );
            }

            // Validar si los datos están vacíos (array vacío o lista vacía)
            var datosJson = JsonSerializer.Serialize(datos);
            var datosJsonTrimmed = datosJson.Trim();
            var datosEstanVacios = datosJsonTrimmed == "[]" || datosJsonTrimmed == "null" || 
                         (datos is System.Collections.ICollection coleccion && coleccion.Count == 0);

            if (datosEstanVacios)
            {
                var mensaje = request.ClassificationId.HasValue
                    ? $"No se encontraron resultados con classification_id={request.ClassificationId.Value}"
                    : "No se encontraron resultados";
                
                return new ObtenerCatalogoDinamicoResultado(
                    Exitoso: false,
                    Mensaje: mensaje,
                    CodigoError: "SIN_RESULTADOS",
                    CodigoHttp: 404
                );
            }

            var mensajeExito = $"{request.TipoCatalogo} obtenidos exitosamente";

            return new ObtenerCatalogoDinamicoResultado(
                Exitoso: true,
                Datos: datos,
                Mensaje: mensajeExito
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo: {TipoCatalogo}", request.TipoCatalogo);

            return new ObtenerCatalogoDinamicoResultado(
                Exitoso: false,
                Mensaje: "Error interno al obtener catálogo",
                CodigoError: "ERROR_INTERNO",
                CodigoHttp: 500,
                Errores: new List<string> { ex.Message }
            );
        }
    }

    private async Task<(ObtenerCatalogoDinamicoResultado? error, string? jsonRaw)> ObtenerDesdeAffinityYGuardarEnCacheAsync(
        string tipoCatalogo,
        Dictionary<string, string> parametrosTransformados,
        string claveRedis,
        CancellationToken cancellationToken)
    {
        try
        {
            var jsonRaw = await _affinityCliente.ObtenerCatalogoAsync(
                tipoCatalogo,
                parametrosTransformados.Count > 0 ? parametrosTransformados : null,
                cancellationToken);

            // Guardar en cache con TTL apropiado
            var ttl = parametrosTransformados.Count > 0
                ? TimeSpan.FromMinutes(30)
                : TimeSpan.FromHours(24);

            await _cache.GuardarAsync(claveRedis, jsonRaw, ttl, cancellationToken);
            return (null, jsonRaw); // Éxito, devolver jsonRaw
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo desde Affinity: {TipoCatalogo}", tipoCatalogo);

            var resultadoError = new ObtenerCatalogoDinamicoResultado(
                Exitoso: false,
                Mensaje: $"Error al obtener catálogo '{tipoCatalogo}' desde Affinity",
                CodigoError: "ERROR_AFFINITY",
                CodigoHttp: 500,
                Errores: new List<string> { ex.Message }
            );
            return (resultadoError, null);
        }
    }

    private object AplicarFiltroClassificationId(JsonElement elementoJson, long classificationIdBuscado)
    {
        try
        {
            var elementosFiltrados = new List<JsonElement>();
            
            foreach (var elemento in elementoJson.EnumerateArray())
            {
                if (TieneClassificationIdCoincidente(elemento, classificationIdBuscado))
                {
                    elementosFiltrados.Add(elemento);
                }
            }
            
            // Siempre actualizar los datos con el resultado del filtro (puede estar vacío)
            if (elementosFiltrados.Count > 0)
            {
                var jsonFiltrado = JsonSerializer.Serialize(elementosFiltrados);
                return JsonSerializer.Deserialize<object>(jsonFiltrado)!;
            }
            
            // Si no hay resultados después del filtro, retornar array vacío
            _logger.LogInformation("No se encontraron elementos con classification_id={ClassificationId}", classificationIdBuscado);
            return new List<object>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al aplicar filtro por classification_id={ClassificationId}, retornando datos sin filtrar", 
                classificationIdBuscado);
            // Continuar con datos sin filtrar si falla el filtrado
            return JsonSerializer.Deserialize<object>(JsonSerializer.Serialize(elementoJson))!;
        }
    }

    private static bool TieneClassificationIdCoincidente(JsonElement elemento, long classificationIdBuscado)
    {
        // Buscar classification_id en diferentes formatos (snake_case y camelCase)
        if (!elemento.TryGetProperty("classification_id", out var classificationIdProp) &&
            !elemento.TryGetProperty("classificationId", out classificationIdProp))
        {
            return false;
        }
        
        long? classId = ObtenerClassificationIdComoLong(classificationIdProp);
        return classId.HasValue && classId.Value == classificationIdBuscado;
    }

    private static long? ObtenerClassificationIdComoLong(JsonElement classificationIdProp)
    {
        // Intentar obtener como long primero
        if (classificationIdProp.TryGetInt64(out var classIdLong))
            return classIdLong;
        
        // Si no es long, intentar como int
        if (classificationIdProp.TryGetInt32(out var classIdInt))
            return classIdInt;
        
        return null;
    }

    private (object datos, JsonElement elementoJson) ParsearJsonConHierarchyCode(
        string? jsonRaw,
        CatalogoConfig config,
        string tipoCatalogo)
    {
        if (string.IsNullOrEmpty(jsonRaw))
            throw new InvalidOperationException("jsonRaw no puede ser null o vacío");

        var elementoJson = JsonSerializer.Deserialize<JsonElement>(jsonRaw!);

        // Agregar hierarchy_code recursivamente si está configurado (100% dinámico)
        if (config.AgregarHierarchyCode)
        {
            try
            {
                // Usar método genérico del proyecto común
                var elementoConHierarchyCode = FormatoTexto.AgregarCampoDerivadoCamelCase(
                    elementoJson, 
                    "hierarchy_label", 
                    "hierarchy_code");
                
                var jsonFinal = JsonSerializer.Serialize(elementoConHierarchyCode);
                var datos = JsonSerializer.Deserialize<object>(jsonFinal)!;
                return (datos, elementoConHierarchyCode);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al agregar hierarchy_code a {TipoCatalogo}, retornando datos originales", tipoCatalogo);
                // Continuar con datos originales si falla
            }
        }

        // Parsear sin hierarchy_code
        var datosSinHierarchy = JsonSerializer.Deserialize<object>(jsonRaw!);
        return (datosSinHierarchy!, elementoJson);
    }

}