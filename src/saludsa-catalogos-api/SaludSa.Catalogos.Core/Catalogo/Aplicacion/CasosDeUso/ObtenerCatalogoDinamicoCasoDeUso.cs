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

            _logger.LogInformation("Consultando catálogo: {TipoCatalogo} con clave: {ClaveRedis}", 
                request.TipoCatalogo, claveRedis);

            // Intentar obtener desde Redis
            var jsonRaw = await _cache.ObtenerRawAsync(claveRedis, cancellationToken);

            // Si no está en cache, obtener desde Affinity
            if (string.IsNullOrEmpty(jsonRaw))
            {
                _logger.LogInformation("Catálogo {TipoCatalogo} no en caché, obteniendo desde Affinity", 
                    request.TipoCatalogo);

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

                    _logger.LogInformation("Catálogo {TipoCatalogo} obtenido y cacheado", request.TipoCatalogo);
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

            // Agregar hierarchy_code recursivamente si está configurado (100% dinámico)
            if (config.AgregarHierarchyCode)
            {
                try
                {
                    var elementoJson = JsonSerializer.Deserialize<JsonElement>(jsonRaw);
                    var elementoConHierarchyCode = AgregarHierarchyCodeRecursivo(elementoJson);
                    datos = JsonSerializer.Deserialize<object>(JsonSerializer.Serialize(elementoConHierarchyCode))!;
                    
                    _logger.LogInformation("Se agregó hierarchy_code a {TipoCatalogo}", request.TipoCatalogo);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error al agregar hierarchy_code a {TipoCatalogo}, retornando datos originales", request.TipoCatalogo);
                    // Continuar con datos originales si falla
                    datos = JsonSerializer.Deserialize<object>(jsonRaw)!;
                }
            }
            else
            {
                datos = JsonSerializer.Deserialize<object>(jsonRaw)!;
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

            var mensajeExito = parametrosTransformados.Any()
                ? $"{request.TipoCatalogo} obtenidos exitosamente"
                : $"{request.TipoCatalogo} obtenidos exitosamente";

            _logger.LogInformation("Catálogo {TipoCatalogo} obtenido exitosamente", request.TipoCatalogo);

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

    /// <summary>
    /// Agrega el campo hierarchy_code recursivamente a todos los elementos del JSON de zonificación
    /// </summary>
    private JsonElement AgregarHierarchyCodeRecursivo(JsonElement elemento)
    {
        if (elemento.ValueKind == JsonValueKind.Array)
        {
            var elementosModificados = new List<JsonElement>();
            foreach (var item in elemento.EnumerateArray())
            {
                elementosModificados.Add(AgregarHierarchyCodeRecursivo(item));
            }
            var jsonArray = JsonSerializer.Serialize(elementosModificados);
            return JsonSerializer.Deserialize<JsonElement>(jsonArray);
        }
        else if (elemento.ValueKind == JsonValueKind.Object)
        {
            var diccionario = new Dictionary<string, object>();
            
            foreach (var propiedad in elemento.EnumerateObject())
            {
                object valor;
                switch (propiedad.Value.ValueKind)
                {
                    case JsonValueKind.Array:
                        valor = AgregarHierarchyCodeRecursivo(propiedad.Value);
                        break;
                    case JsonValueKind.Object:
                        valor = AgregarHierarchyCodeRecursivo(propiedad.Value);
                        break;
                    case JsonValueKind.String:
                        valor = propiedad.Value.GetString() ?? string.Empty;
                        break;
                    case JsonValueKind.Number:
                        if (propiedad.Value.TryGetInt64(out var intVal))
                            valor = intVal;
                        else
                            valor = propiedad.Value.GetDouble();
                        break;
                    case JsonValueKind.True:
                        valor = true;
                        break;
                    case JsonValueKind.False:
                        valor = false;
                        break;
                    case JsonValueKind.Null:
                        valor = null!;
                        break;
                    default:
                        valor = propiedad.Value.GetRawText();
                        break;
                }
                diccionario[propiedad.Name] = valor;
            }

            // Agregar hierarchy_code si existe hierarchy_label
            if (elemento.TryGetProperty("hierarchy_label", out var hierarchyLabel))
            {
                var labelText = hierarchyLabel.GetString();
                if (!string.IsNullOrEmpty(labelText))
                {
                    diccionario["hierarchy_code"] = FormatoTexto.ConvertirACamelCase(labelText);
                }
            }

            var jsonString = JsonSerializer.Serialize(diccionario);
            return JsonSerializer.Deserialize<JsonElement>(jsonString);
        }

        return elemento;
    }
}