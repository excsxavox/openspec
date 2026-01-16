using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener catálogos por clave (para gRPC)
/// Encapsula validaciones, construcción de claves, y serialización
/// </summary>
public class ObtenerCatalogoPorClaveGrpcCasoDeUso : IObtenerCatalogoPorClaveGrpcCasoDeUso
{
    private readonly IServicioCache _cache;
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
        IConstruccionClaveCacheServicio construccionClaveCache,
        IOptions<AffinityEndpointsOptions> catalogosOptions,
        ILogger<ObtenerCatalogoPorClaveGrpcCasoDeUso> logger)
    {
        _cache = cache;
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

            if (string.IsNullOrEmpty(datos))
            {
                // Si no está en Redis, retornar error
                // Nota: Para catálogos desde BD se requiere idCompania, que debería venir en el request gRPC
                return new ObtenerCatalogoPorClaveGrpcResultado(
                    Exitoso: false,
                    Mensaje: null,
                    DatosJson: null,
                    TotalRegistros: 0,
                    Error: $"Catálogo '{tipoCatalogo}' no encontrado en caché.");
            }

            // 5. Serializar a JSON con opciones específicas
            var datosJson = ObtenerCatalogoPorClaveGrpcCasoDeUso.SerializarJson(datos);

            // 6. Contar registros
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

