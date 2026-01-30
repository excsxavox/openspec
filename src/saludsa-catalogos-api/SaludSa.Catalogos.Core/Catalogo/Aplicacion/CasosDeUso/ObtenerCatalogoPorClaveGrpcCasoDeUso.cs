using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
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
    private readonly ILogger<ObtenerCatalogoPorClaveGrpcCasoDeUso> _logger;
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
        ILogger<ObtenerCatalogoPorClaveGrpcCasoDeUso> logger)
    {
        _cache = cache;
        _affinityCliente = affinityCliente;
        _construccionClaveCache = construccionClaveCache;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
        _logger = logger;
    }

    public async Task<ObtenerCatalogoPorClaveGrpcResultado> EjecutarAsync(
        ObtenerCatalogoPorClaveGrpcRequest request,
        CancellationToken cancellationToken = default)
    {
        var tipoCatalogo = request.TipoCatalogo;
        var id = request.Id;

        try
        {
            // 1. Verificar si el catálogo está configurado en AffinityEndpointsOptions
            _catalogosConfig.TryGetValue(tipoCatalogo, out var config);

            // 2. Si está configurado, validar dependencias y construir clave según configuración
            Dictionary<string, string> parametros;
            string clave;

            if (config != null)
            {
                // Catálogo configurado en Affinity - validar dependencias
                var requiereId = !string.IsNullOrEmpty(config.UsarDataDe) || 
                                (config.Parametros != null && config.Parametros.Count > 0);
                if (requiereId && id <= 0)
                {
                    return new ObtenerCatalogoPorClaveGrpcResultado(
                        Exitoso: false,
                        Mensaje: null,
                        DatosJson: null,
                        TotalRegistros: 0,
                        Error: $"El catálogo '{tipoCatalogo}' requiere un ID");
                }

                // Construir clave de caché usando el servicio según configuración
                // IMPORTANTE: Usar EnviarComo (nombre del parámetro en la clave Redis) en lugar de ExtraerPropiedad
                // Ejemplo: Para "planes", ExtraerPropiedad="id" pero EnviarComo="sponsor_id"
                // La clave debe ser: affinity:catalogos:planes:sponsor_id=9 (no id=9)
                var nombreParametro = config.EnviarComo ?? config.ExtraerPropiedad ?? "id";
                parametros = id > 0 
                    ? new Dictionary<string, string> { [nombreParametro] = id.ToString() }
                    : new Dictionary<string, string>();

                clave = _construccionClaveCache.Construir(tipoCatalogo, parametros);
            }
            else
            {
                // Catálogo NO configurado en Affinity (ej: CERTIFICADOS desde BD)
                // Intentar buscar directamente en Redis con clave simple
                parametros = id > 0 
                    ? new Dictionary<string, string> { ["id"] = id.ToString() }
                    : new Dictionary<string, string>();

                clave = _construccionClaveCache.Construir(tipoCatalogo, parametros);
            }

            // 4. Obtener desde caché
            var datos = await _cache.ObtenerRawAsync(clave, cancellationToken);
            
            // Verificar si Redis tiene un array vacío (indica que no hay datos para estos parámetros)
            var esArrayVacio = !string.IsNullOrEmpty(datos) && (datos.Trim() == "[]" || datos.Trim() == "null");
            if (esArrayVacio)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        "Redis contiene array vacío para catálogo '{TipoCatalogo}' con parámetros: {Parametros}. No se consultará Affinity.",
                        tipoCatalogo, string.Join(", ", parametros.Select(p => $"{p.Key}={p.Value}")));
                }
                return new ObtenerCatalogoPorClaveGrpcResultado(
                    Exitoso: false,
                    Mensaje: null,
                    DatosJson: null,
                    TotalRegistros: 0,
                    Error: $"Catálogo '{tipoCatalogo}' no encontrado (array vacío en caché).");
            }

            // 5. Si no está en Redis y está configurado en Affinity, intentar obtenerlo desde Affinity
            if (string.IsNullOrEmpty(datos) && config != null)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation(
                        "Catálogo '{TipoCatalogo}' no encontrado en caché (clave: {Clave}). Intentando obtener desde Affinity con parámetros: {Parametros}",
                        tipoCatalogo, clave, string.Join(", ", parametros.Select(p => $"{p.Key}={p.Value}")));
                }

                try
                {
                    // Obtener desde Affinity usando los parámetros construidos
                    // Los parámetros ya están en el formato correcto (EnviarComo) para Affinity
                    var datosAffinity = await _affinityCliente.ObtenerCatalogoAsync(
                        tipoCatalogo,
                        parametros.Count > 0 ? parametros : null,
                        cancellationToken);

                    if (!string.IsNullOrEmpty(datosAffinity))
                    {
                        // Guardar en caché con TTL según si tiene parámetros o no
                        var ttl = parametros.Count > 0
                            ? TimeSpan.FromMinutes(30)
                            : TimeSpan.FromHours(24);
                        await _cache.GuardarAsync(clave, datosAffinity, ttl, cancellationToken);
                        datos = datosAffinity;

                        if (_logger.IsEnabled(LogLevel.Information))
                        {
                            var preview = datosAffinity.Length > 200 
                                ? string.Concat(datosAffinity.AsSpan(0, 200), "...") 
                                : datosAffinity;
                            _logger.LogInformation(
                                "Catálogo '{TipoCatalogo}' obtenido desde Affinity y guardado en caché (clave: {Clave}). Preview: {Preview}",
                                tipoCatalogo, clave, preview);
                        }
                    }
                    else
                    {
                        // Affinity retornó vacío
                        if (_logger.IsEnabled(LogLevel.Warning))
                        {
                            _logger.LogWarning(
                                "Catálogo '{TipoCatalogo}' no encontrado en Affinity (respuesta vacía) con parámetros: {Parametros}",
                                tipoCatalogo, string.Join(", ", parametros.Select(p => $"{p.Key}={p.Value}")));
                        }
                        return new ObtenerCatalogoPorClaveGrpcResultado(
                            Exitoso: false,
                            Mensaje: null,
                            DatosJson: null,
                            TotalRegistros: 0,
                            Error: $"Catálogo '{tipoCatalogo}' no encontrado en caché ni en Affinity.");
                    }
                }
                catch (Exception ex)
                {
                    if (_logger.IsEnabled(LogLevel.Error))
                    {
                        _logger.LogError(ex, 
                            "Error al obtener catálogo '{TipoCatalogo}' desde Affinity con parámetros: {Parametros}, clave Redis: {Clave}",
                            tipoCatalogo, 
                            string.Join(", ", parametros.Select(p => $"{p.Key}={p.Value}")),
                            clave);
                    }
                    return new ObtenerCatalogoPorClaveGrpcResultado(
                        Exitoso: false,
                        Mensaje: null,
                        DatosJson: null,
                        TotalRegistros: 0,
                        Error: $"Error al obtener catálogo '{tipoCatalogo}' desde Affinity: {ex.Message}");
                }
            }
            else if (string.IsNullOrEmpty(datos))
            {
                // Catálogo NO configurado en Affinity y no está en Redis
                // Nota: Para catálogos desde BD se requiere idCompania, que debería venir en el request gRPC
                return new ObtenerCatalogoPorClaveGrpcResultado(
                    Exitoso: false,
                    Mensaje: null,
                    DatosJson: null,
                    TotalRegistros: 0,
                    Error: $"Catálogo '{tipoCatalogo}' no encontrado en caché.");
            }

            // 6. Serializar a JSON con opciones específicas
            var datosJson = ObtenerCatalogoPorClaveGrpcCasoDeUso.SerializarJson(datos);

            // 7. Contar registros
            var totalRegistros = ObtenerCatalogoPorClaveGrpcCasoDeUso.ContarRegistros(datos);

            return new ObtenerCatalogoPorClaveGrpcResultado(
                Exitoso: true,
                Mensaje: $"{tipoCatalogo} obtenido exitosamente",
                DatosJson: datosJson,
                TotalRegistros: totalRegistros);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
                _logger.LogError(ex, "Error al obtener catalogo gRPC: {TipoCatalogo}", tipoCatalogo);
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
}

