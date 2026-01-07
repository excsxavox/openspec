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
    private readonly IDeterminadorErrorServicio _determinadorError;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;
    private readonly ILogger<ObtenerCatalogoDinamicoCasoDeUso> _logger;

    public ObtenerCatalogoDinamicoCasoDeUso(
        IServicioCache cache,
        IServicioAffinityCliente affinityCliente,
        ITransformadorParametrosServicio transformadorParametros,
        IConstruccionClaveCacheServicio construccionClaveCache,
        IDeterminadorErrorServicio determinadorError,
        IOptions<AffinityEndpointsOptions> catalogosOptions,
        ILogger<ObtenerCatalogoDinamicoCasoDeUso> logger)
    {
        _cache = cache;
        _affinityCliente = affinityCliente;
        _transformadorParametros = transformadorParametros;
        _construccionClaveCache = construccionClaveCache;
        _determinadorError = determinadorError;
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
            if (!_catalogosConfig.ContainsKey(request.TipoCatalogo))
            {
                return new ObtenerCatalogoDinamicoResultado(
                    Exitoso: false,
                    Mensaje: $"Tipo de catálogo no válido: {request.TipoCatalogo}",
                    CodigoError: "CATALOGO_NO_CONFIGURADO",
                    CodigoHttp: 400,
                    Errores: new List<string> { $"Los catálogos configurados son: {string.Join(", ", _catalogosConfig.Keys)}" }
                );
            }

            var config = _catalogosConfig[request.TipoCatalogo];

            // Transformar parámetros según configuración
            var parametrosTransformados = _transformadorParametros.Transformar(request.Parametros, config);

            // Construir clave de Redis
            var claveRedis = _construccionClaveCache.Construir(request.TipoCatalogo, parametrosTransformados);

            // Intentar obtener desde Redis
            var jsonRaw = await _cache.ObtenerRawAsync(claveRedis, cancellationToken);

            // Verificar si Redis devolvió datos
            var redisTieneDatos = !string.IsNullOrEmpty(jsonRaw);
            var redisTieneArrayVacio = redisTieneDatos && (jsonRaw.Trim() == "[]" || jsonRaw.Trim() == "null");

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
            var debeObtenerDesdeAffinity = !redisTieneDatos;

            if (debeObtenerDesdeAffinity)
            {

                try
                {
                    jsonRaw = await _affinityCliente.ObtenerCatalogoAsync(
                        request.TipoCatalogo,
                        parametrosTransformados.Any() ? parametrosTransformados : null,
                        cancellationToken);

                    // Guardar en cache con TTL apropiado
                    var ttl = parametrosTransformados.Any()
                        ? TimeSpan.FromMinutes(30)
                        : TimeSpan.FromHours(24);

                    await _cache.GuardarAsync(claveRedis, jsonRaw, ttl, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al obtener catálogo desde Affinity: {TipoCatalogo}", request.TipoCatalogo);

                    return new ObtenerCatalogoDinamicoResultado(
                        Exitoso: false,
                        Mensaje: $"Error al obtener catálogo '{request.TipoCatalogo}' desde Affinity",
                        CodigoError: "ERROR_AFFINITY",
                        CodigoHttp: 500,
                        Errores: new List<string> { ex.Message }
                    );
                }
            }

            // Parsear JSON
            object datos;
            JsonElement elementoJson;

            // Agregar hierarchy_code recursivamente si está configurado (100% dinámico)
            if (config.AgregarHierarchyCode)
            {
                try
                {
                    elementoJson = JsonSerializer.Deserialize<JsonElement>(jsonRaw);
                    
                    // Usar método genérico del proyecto común
                    var elementoConHierarchyCode = FormatoTexto.AgregarCampoDerivadoCamelCase(
                        elementoJson, 
                        "hierarchy_label", 
                        "hierarchy_code");
                    
                    var jsonFinal = JsonSerializer.Serialize(elementoConHierarchyCode);
                    datos = JsonSerializer.Deserialize<object>(jsonFinal)!;
                    elementoJson = elementoConHierarchyCode;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error al agregar hierarchy_code a {TipoCatalogo}, retornando datos originales", request.TipoCatalogo);
                    // Continuar con datos originales si falla
                    elementoJson = JsonSerializer.Deserialize<JsonElement>(jsonRaw);
                    datos = JsonSerializer.Deserialize<object>(jsonRaw)!;
                }
            }
            else
            {
                elementoJson = JsonSerializer.Deserialize<JsonElement>(jsonRaw);
                datos = JsonSerializer.Deserialize<object>(jsonRaw)!;
            }

            // Aplicar filtro por classification_id si se especificó
            if (request.ClassificationId.HasValue)
            {
                _logger.LogInformation("Aplicando filtro por classification_id={ClassificationId} para catálogo {TipoCatalogo}", 
                    request.ClassificationId.Value, request.TipoCatalogo);
                
                if (elementoJson.ValueKind != JsonValueKind.Array)
                {
                    _logger.LogWarning("Los datos del catálogo {TipoCatalogo} no son un array (tipo: {TipoValor}), no se puede aplicar filtro", 
                        request.TipoCatalogo, elementoJson.ValueKind);
                }
                else
                {
                    try
                    {
                        var elementosFiltrados = new List<JsonElement>();
                        var totalElementos = 0;
                        
                        foreach (var elemento in elementoJson.EnumerateArray())
                        {
                            totalElementos++;
                            
                            // Buscar classification_id en diferentes formatos (snake_case y camelCase)
                            JsonElement classificationIdProp;
                            bool tieneClassificationId = elemento.TryGetProperty("classification_id", out classificationIdProp) ||
                                                       elemento.TryGetProperty("classificationId", out classificationIdProp);
                            
                            if (tieneClassificationId)
                            {
                                long? classId = null;
                                
                                // Intentar obtener como long primero
                                if (classificationIdProp.TryGetInt64(out var classIdLong))
                                {
                                    classId = classIdLong;
                                }
                                // Si no es long, intentar como int
                                else if (classificationIdProp.TryGetInt32(out var classIdInt))
                                {
                                    classId = classIdInt;
                                }
                                
                                // Comparar si se obtuvo un valor válido (comparar como long para evitar problemas de tipo)
                                if (classId.HasValue && classId.Value == (long)request.ClassificationId.Value)
                                {
                                    elementosFiltrados.Add(elemento);
                                }
                            }
                        }
                        
                        _logger.LogInformation("Filtrado completado. Total elementos: {Total}, Filtrados: {Filtrados}, classification_id buscado: {ClassificationId}", 
                            totalElementos, elementosFiltrados.Count, request.ClassificationId.Value);
                        
                        // Siempre actualizar los datos con el resultado del filtro (puede estar vacío)
                        if (elementosFiltrados.Count > 0)
                        {
                            var jsonFiltrado = JsonSerializer.Serialize(elementosFiltrados);
                            datos = JsonSerializer.Deserialize<object>(jsonFiltrado)!;
                            _logger.LogInformation("Filtrado aplicado exitosamente. Resultados: {Total}", elementosFiltrados.Count);
                        }
                        else
                        {
                            // Si no hay resultados después del filtro, retornar array vacío
                            datos = new List<object>();
                            _logger.LogInformation("No se encontraron elementos con classification_id={ClassificationId}", request.ClassificationId.Value);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error al aplicar filtro por classification_id={ClassificationId}, retornando datos sin filtrar", 
                            request.ClassificationId.Value);
                        // Continuar con datos sin filtrar si falla el filtrado
                    }
                }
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
            var datosEstanVacios = datosJson.Trim() == "[]" || datosJson.Trim() == "null" || 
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

            var mensajeExito = parametrosTransformados.Any()
                ? $"{request.TipoCatalogo} obtenidos exitosamente"
                : $"{request.TipoCatalogo} obtenidos exitosamente";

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

}