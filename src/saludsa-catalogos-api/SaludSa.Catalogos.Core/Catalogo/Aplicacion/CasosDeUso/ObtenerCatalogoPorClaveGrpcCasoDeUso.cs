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
            // 1. Validar que el catálogo esté configurado
            if (!_catalogosConfig.ContainsKey(tipoCatalogo))
            {
                var catalogosValidos = string.Join(", ", _catalogosConfig.Keys);
                return new ObtenerCatalogoPorClaveGrpcResultado(
                    Exitoso: false,
                    Mensaje: null,
                    DatosJson: null,
                    TotalRegistros: 0,
                    Error: $"Tipo de catálogo no válido. Válidos: {catalogosValidos}");
            }

            var config = _catalogosConfig[tipoCatalogo];

            // 2. Validar que catálogos con dependencias tengan ID (dinámico basado en configuración)
            var requiereId = !string.IsNullOrEmpty(config.UsarDataDe) || 
                            (config.Parametros != null && config.Parametros.Any());
            if (requiereId && id <= 0)
            {
                return new ObtenerCatalogoPorClaveGrpcResultado(
                    Exitoso: false,
                    Mensaje: null,
                    DatosJson: null,
                    TotalRegistros: 0,
                    Error: $"El catálogo '{tipoCatalogo}' requiere un ID");
            }

            // 3. Construir clave de caché usando el servicio
            // IMPORTANTE: Usar "EnviarComo" (el nombre del parámetro que se envía a Affinity)
            // en lugar de "ExtraerPropiedad" (el nombre de la propiedad que se extrae del origen)
            // Esto asegura que la clave coincida con la usada durante la precarga
            var parametros = id > 0 
                ? new Dictionary<string, string> { [config.EnviarComo ?? config.ExtraerPropiedad ?? "id"] = id.ToString() }
                : new Dictionary<string, string>();

            var clave = _construccionClaveCache.Construir(tipoCatalogo, parametros);

            _logger.LogInformation("Consultando catálogo gRPC: {TipoCatalogo} con clave: {Clave}", tipoCatalogo, clave);

            // 4. Obtener desde caché
            var datos = await _cache.ObtenerRawAsync(clave, cancellationToken);

            if (string.IsNullOrEmpty(datos))
            {
                return new ObtenerCatalogoPorClaveGrpcResultado(
                    Exitoso: false,
                    Mensaje: null,
                    DatosJson: null,
                    TotalRegistros: 0,
                    Error: $"Catálogo '{tipoCatalogo}' no encontrado en caché. Ejecuta PrecargarCatalogos primero.");
            }

            // 5. Serializar a JSON con opciones específicas
            var datosJson = SerializarJson(datos);

            // 6. Contar registros
            var totalRegistros = ContarRegistros(datos);

            _logger.LogInformation("Catálogo gRPC obtenido: {Tipo}, registros: {Total}", tipoCatalogo, totalRegistros);

            return new ObtenerCatalogoPorClaveGrpcResultado(
                Exitoso: true,
                Mensaje: $"{tipoCatalogo} obtenido exitosamente",
                DatosJson: datosJson,
                TotalRegistros: totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo gRPC: {TipoCatalogo}", tipoCatalogo);
            return new ObtenerCatalogoPorClaveGrpcResultado(
                Exitoso: false,
                Mensaje: null,
                DatosJson: null,
                TotalRegistros: 0,
                Error: $"Error al obtener catálogo: {ex.Message}");
        }
    }

    private string SerializarJson(string datosRaw)
    {
        try
        {
            var elemento = JsonSerializer.Deserialize<JsonElement>(datosRaw);
            return JsonSerializer.Serialize(elemento, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            });
        }
        catch
        {
            return datosRaw;
        }
    }

    private int ContarRegistros(string datosJson)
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

