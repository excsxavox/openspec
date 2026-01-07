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
    private readonly IObtenerCatalogoDetallesCasoDeUso _obtenerCatalogoDetallesCasoDeUso;
    private readonly ILogger<ObtenerCatalogoPorClaveGrpcCasoDeUso> _logger;

    public ObtenerCatalogoPorClaveGrpcCasoDeUso(
        IServicioCache cache,
        IConstruccionClaveCacheServicio construccionClaveCache,
        IOptions<AffinityEndpointsOptions> catalogosOptions,
        IObtenerCatalogoDetallesCasoDeUso obtenerCatalogoDetallesCasoDeUso,
        ILogger<ObtenerCatalogoPorClaveGrpcCasoDeUso> logger)
    {
        _cache = cache;
        _construccionClaveCache = construccionClaveCache;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
        _obtenerCatalogoDetallesCasoDeUso = obtenerCatalogoDetallesCasoDeUso;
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
            var config = _catalogosConfig.ContainsKey(tipoCatalogo) 
                ? _catalogosConfig[tipoCatalogo] 
                : null;

            // 2. Si está configurado, validar dependencias y construir clave según configuración
            Dictionary<string, string> parametros;
            string clave;

            if (config != null)
            {
                // Catálogo configurado en Affinity - validar dependencias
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
                _logger.LogInformation(
                    "Catálogo '{TipoCatalogo}' no está en configuración de Affinity. Buscando directamente en Redis...",
                    tipoCatalogo);
                
                parametros = id > 0 
                    ? new Dictionary<string, string> { ["id"] = id.ToString() }
                    : new Dictionary<string, string>();

                clave = _construccionClaveCache.Construir(tipoCatalogo, parametros);
            }

            _logger.LogInformation("Consultando catálogo gRPC: {TipoCatalogo} con clave: {Clave}", tipoCatalogo, clave);

            // 4. Obtener desde caché
            var datos = await _cache.ObtenerRawAsync(clave, cancellationToken);

            if (string.IsNullOrEmpty(datos))
            {
                // Si no está en Redis, intentar obtener desde la base de datos (para catálogos como CERTIFICADOS)
                _logger.LogInformation(
                    "Catálogo '{TipoCatalogo}' no encontrado en Redis. Intentando obtener desde BD...",
                    tipoCatalogo);

                var resultadoBd = await _obtenerCatalogoDetallesCasoDeUso.EjecutarAsync(tipoCatalogo, idEmpresa: null, cancellationToken);

                if (resultadoBd.EsExitoso && resultadoBd.Valor != null)
                {
                    // Serializar el CatalogoCompletoDto a JSON
                    var datosJsonBd = JsonSerializer.Serialize(resultadoBd.Valor, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        WriteIndented = false
                    });

                    var totalRegistrosBd = resultadoBd.Valor.TotalDetalles;

                    _logger.LogInformation(
                        "Catálogo gRPC obtenido desde BD: {Tipo}, registros: {Total}",
                        tipoCatalogo, totalRegistrosBd);

                    return new ObtenerCatalogoPorClaveGrpcResultado(
                        Exitoso: true,
                        Mensaje: $"{tipoCatalogo} obtenido exitosamente desde BD",
                        DatosJson: datosJsonBd,
                        TotalRegistros: totalRegistrosBd);
                }
                else
                {
                    return new ObtenerCatalogoPorClaveGrpcResultado(
                        Exitoso: false,
                        Mensaje: null,
                        DatosJson: null,
                        TotalRegistros: 0,
                        Error: $"Catálogo '{tipoCatalogo}' no encontrado en caché ni en BD. {resultadoBd.Error}");
                }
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

