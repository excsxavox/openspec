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

            // Verificar si el JSON está vacío (array vacío o null)
            var esVacio = string.IsNullOrEmpty(jsonRaw) || 
                         (jsonRaw.Trim() == "[]" || jsonRaw.Trim() == "null");

            if (esVacio && !string.IsNullOrEmpty(jsonRaw))
            {
                jsonRaw = null; // Forzar obtención desde Affinity
            }

            // Si no está en cache o está vacío, obtener desde Affinity
            if (esVacio)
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

            // Agregar hierarchy_code recursivamente si está configurado (100% dinámico)
            if (config.AgregarHierarchyCode)
            {
                try
                {
                    var elementoJson = JsonSerializer.Deserialize<JsonElement>(jsonRaw);
                    
                    // Usar método genérico del proyecto común
                    var elementoConHierarchyCode = FormatoTexto.AgregarCampoDerivadoCamelCase(
                        elementoJson, 
                        "hierarchy_label", 
                        "hierarchy_code");
                    
                    var jsonFinal = JsonSerializer.Serialize(elementoConHierarchyCode);
                    datos = JsonSerializer.Deserialize<object>(jsonFinal)!;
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

            // Validar si los datos están vacíos (array vacío o lista vacía)
            var datosJson = JsonSerializer.Serialize(datos);
            var datosEstanVacios = datosJson.Trim() == "[]" || datosJson.Trim() == "null" || 
                         (datos is System.Collections.ICollection coleccion && coleccion.Count == 0);

            if (datosEstanVacios)
            {
                return new ObtenerCatalogoDinamicoResultado(
                    Exitoso: false,
                    Mensaje: "No se encontraron resultados",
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