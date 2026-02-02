using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener catálogos por clave (para gRPC)
/// Encapsula validaciones, construcción de claves, y serialización
/// </summary>
public class ObtenerCatalogoPorClaveGrpcCasoDeUso : IObtenerCatalogoPorClaveGrpcCasoDeUso
{
    private readonly IServicioCache _cache;
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly IConstruccionClaveCacheServicio _construccionClaveCache;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;
    private readonly ILoggerPort _loggerEventGrid;
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public ObtenerCatalogoPorClaveGrpcCasoDeUso(
        IServicioCache cache,
        IServicioAffinityCliente affinityCliente,
        IConstruccionClaveCacheServicio construccionClaveCache,
        IOptions<AffinityEndpointsOptions> catalogosOptions,
        ILoggerPort loggerEventGrid)
    {
        _cache = cache;
        _affinityCliente = affinityCliente;
        _construccionClaveCache = construccionClaveCache;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ObtenerCatalogoPorClaveGrpcResultado> EjecutarAsync(
        ObtenerCatalogoPorClaveGrpcRequest request,
        CancellationToken cancellationToken = default)
    {
        var tipoCatalogo = request.TipoCatalogo;
        var id = request.Id;

        try
        {
            _catalogosConfig.TryGetValue(tipoCatalogo, out var config);
            (Dictionary<string, string> parametros, string clave, ObtenerCatalogoPorClaveGrpcResultado? errorValidacion) = ConstruirParametrosYClave(config, tipoCatalogo, id);
            if (errorValidacion != null)
            {
                return errorValidacion;
            }

            var datos = await ObtenerDatosDesdeCacheOAffinityAsync(clave, parametros, tipoCatalogo, config, cancellationToken);
            if (datos == null)
            {
                return CrearResultadoError(tipoCatalogo, config != null 
                    ? $"Catálogo '{tipoCatalogo}' no encontrado en caché ni en Affinity." 
                    : $"Catálogo '{tipoCatalogo}' no encontrado en caché.");
            }

            var datosJson = SerializarJson(datos);
            var totalRegistros = ContarRegistros(datos);

            return new ObtenerCatalogoPorClaveGrpcResultado(
                Exitoso: true,
                Mensaje: $"{tipoCatalogo} obtenido exitosamente",
                DatosJson: datosJson,
                TotalRegistros: totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener catalogo gRPC",
                ex,
                new Dictionary<string, string> { { "TipoCatalogo", tipoCatalogo } });
            return new ObtenerCatalogoPorClaveGrpcResultado(
                Exitoso: false,
                Mensaje: null,
                DatosJson: null,
                TotalRegistros: 0,
                Error: $"Error al obtener catálogo: {ex.Message}");
        }
    }

    private static string SerializarJson(string datosRaw)
    {
        try
        {
            var elemento = JsonSerializer.Deserialize<JsonElement>(datosRaw);
            return JsonSerializer.Serialize(elemento, JsonSerializerOptions);
        }
        catch
        {
            return datosRaw;
        }
    }

    private static int ContarRegistros(string datosJson)
    {
        try
        {
            var elemento = JsonSerializer.Deserialize<JsonElement>(datosJson);
            
            if (elemento.ValueKind == JsonValueKind.Array)
            {
                return elemento.GetArrayLength();
            }
            
            return 1;
        }
        catch
        {
            return 0;
        }
    }

    private (Dictionary<string, string> parametros, string clave, ObtenerCatalogoPorClaveGrpcResultado? errorValidacion) ConstruirParametrosYClave(
        CatalogoConfig? config,
        string tipoCatalogo,
        long? id)
    {
        if (config == null)
        {
            return (new Dictionary<string, string>(), string.Empty, new ObtenerCatalogoPorClaveGrpcResultado(
                Exitoso: false,
                Mensaje: null,
                DatosJson: null,
                TotalRegistros: 0,
                Error: $"Tipo de catálogo no válido: {tipoCatalogo}"));
        }

        var parametros = new Dictionary<string, string>();
        if (id.HasValue)
        {
            // Usar el nombre del parámetro según la configuración del catálogo
            // Para 'planes' y 'zonificacion' se usa 'sponsor_id', para otros catálogos se usa 'id'
            var nombreParametro = tipoCatalogo switch
            {
                "planes" => "sponsor_id",
                "zonificacion" => "sponsor_id",
                "ciudades" => "id", // ciudades usa id (provincia_id)
                _ => "id" // Por defecto usar 'id'
            };
            
            parametros[nombreParametro] = id.Value.ToString();
        }

        var clave = _construccionClaveCache.Construir(tipoCatalogo, parametros);
        return (parametros, clave, null);
    }

    private static ObtenerCatalogoPorClaveGrpcResultado CrearResultadoError(string tipoCatalogo, string mensaje)
    {
        return new ObtenerCatalogoPorClaveGrpcResultado(
            Exitoso: false,
            Mensaje: null,
            DatosJson: null,
            TotalRegistros: 0,
            Error: mensaje);
    }

    private async Task<string?> ObtenerDatosDesdeCacheOAffinityAsync(
        string clave,
        Dictionary<string, string> parametros,
        string tipoCatalogo,
        CatalogoConfig? config,
        CancellationToken cancellationToken)
    {
        var jsonRaw = await _cache.ObtenerRawAsync(clave, cancellationToken);
        var redisTieneDatos = !string.IsNullOrEmpty(jsonRaw);
        var redisTieneArrayVacio = redisTieneDatos && (jsonRaw!.Trim() == "[]" || jsonRaw.Trim() == "null");

        if (redisTieneArrayVacio)
        {
            return null;
        }

        if (!redisTieneDatos && config != null)
        {
            try
            {
                var jsonRawAffinity = await _affinityCliente.ObtenerCatalogoAsync(tipoCatalogo, parametros, cancellationToken);
                
                if (!string.IsNullOrEmpty(jsonRawAffinity))
                {
                    // Usar TTL basado en si hay parámetros (igual que ObtenerCatalogoDinamicoCasoDeUso)
                    var ttl = parametros.Count > 0
                        ? TimeSpan.FromMinutes(30)
                        : TimeSpan.FromHours(24);
                    await _cache.GuardarAsync(clave, jsonRawAffinity, ttl, cancellationToken);
                    return jsonRawAffinity;
                }
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener catálogo desde Affinity",
                    ex,
                    new Dictionary<string, string> 
                    { 
                        { "TipoCatalogo", tipoCatalogo },
                        { "Clave", clave },
                        { "Parametros", string.Join(", ", parametros.Select(p => $"{p.Key}={p.Value}")) }
                    });
            }
        }

        return jsonRaw;
    }
}

