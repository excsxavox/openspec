using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dtos;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioDependientes para consultar dependientes desde Affinity API
/// mediante la API de conexión externa
/// </summary>
public class ServicioDependientes : IServicioDependientes
{
    private const string CLAVE_LOG_NUMERO_CERTIFICADO = "NumeroCertificado";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";
    private const string CLAVE_LOG_STATUS_CODE = "StatusCode";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _loggerEventGrid;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Inicializa una nueva instancia del servicio de dependientes
    /// </summary>
    public ServicioDependientes(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILoggerPort loggerEventGrid)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los dependientes de un contrato desde Affinity API mediante la API de conexión externa
    /// </summary>
    public async Task<List<DependienteExternoDto>> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroCertificado))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar dependientes con número de certificado vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, "null o vacío" }
                });
            return new List<DependienteExternoDto>();
        }

        try
        {
            var httpClient = CrearHttpClient();
            var conexionExternaBaseUrl = ObtenerBaseUrlConexionExterna();
            var endpoint = $"{conexionExternaBaseUrl}api/conexion-externa/v1/affinity/dependientes/{numeroCertificado}";

            var response = await httpClient.GetAsync(endpoint, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _loggerEventGrid.Warning(
                    "Error al consultar dependientes desde API de conexión externa",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                        { CLAVE_LOG_STATUS_CODE, ((int)response.StatusCode).ToString() },
                        { CLAVE_LOG_MENSAJE, errorContent }
                    });
                return new List<DependienteExternoDto>();
            }

            var dependientes = await response.Content.ReadFromJsonAsync<List<DependienteExternoDto>>(
                JsonOptions,
                cancellationToken);

            return dependientes ?? new List<DependienteExternoDto>();
        }
        catch (HttpRequestException ex)
        {
            _loggerEventGrid.Error(
                "Error de red al consultar dependientes desde API de conexión externa",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteExternoDto>();
        }
        catch (TaskCanceledException ex)
        {
            _loggerEventGrid.Warning(
                "Timeout al consultar dependientes desde API de conexión externa",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteExternoDto>();
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta de dependientes desde API de conexión externa",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteExternoDto>();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar dependientes desde API de conexión externa",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return new List<DependienteExternoDto>();
        }
    }

    /// <summary>
    /// Crea y configura un HttpClient para consultar la API de conexión externa
    /// </summary>
    private HttpClient CrearHttpClient()
    {
        var httpClient = _httpClientFactory.CreateClient("ConexionExternaApi");
        httpClient.Timeout = TimeSpan.FromSeconds(60);
        httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
        return httpClient;
    }

    /// <summary>
    /// Obtiene la URL base de la API de conexión externa desde la configuración
    /// </summary>
    private string ObtenerBaseUrlConexionExterna()
    {
        var baseUrl = _configuration["ConexionExternaApi:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "La configuración 'ConexionExternaApi:BaseUrl' no está definida. " +
                "Debe venir de Key Vault: ConexionExternaApi--BaseUrl o configurarse en appsettings.json");
        }

        // Normalizar la URL base asegurando que termine con '/'
        var normalizedUrl = baseUrl.TrimEnd();
        if (!normalizedUrl.EndsWith('/'))
        {
            normalizedUrl += '/';
        }

        return normalizedUrl;
    }
}
