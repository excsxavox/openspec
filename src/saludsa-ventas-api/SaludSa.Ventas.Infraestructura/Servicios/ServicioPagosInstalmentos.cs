using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dtos;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioPagosInstalmentos para consultar pagos e instalmentos desde Affinity API
/// mediante la API de conexión externa
/// </summary>
public class ServicioPagosInstalmentos : IServicioPagosInstalmentos
{
    private const string CLAVE_LOG_ID_CONTRATO = "IdContrato";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";
    private const string CLAVE_LOG_STATUS_CODE = "StatusCode";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _loggerEventGrid;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
        // No usar PropertyNamingPolicy porque la API usa nombres mixtos (Total_paid, total_credit_note, etc.)
    };

    /// <summary>
    /// Inicializa una nueva instancia del servicio de pagos e instalmentos
    /// </summary>
    public ServicioPagosInstalmentos(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILoggerPort loggerEventGrid)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los pagos e instalmentos de un contrato desde Affinity API mediante la API de conexión externa
    /// </summary>
    public async Task<PagosInstalmentosExternoDto?> ObtenerPagosInstalmentosAsync(
        string idContrato,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idContrato))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar pagos con ID de contrato vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, "null o vacío" }
                });
            return null;
        }

        try
        {
            var httpClient = CrearHttpClient();
            var conexionExternaBaseUrl = ObtenerBaseUrlConexionExterna();
            var endpoint = $"{conexionExternaBaseUrl}api/conexion-externa/v1/affinity/pagos-instalmentos/{idContrato}";

            var response = await httpClient.GetAsync(endpoint, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _loggerEventGrid.Warning(
                    "Error al consultar pagos desde API de conexión externa",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_CONTRATO, idContrato },
                        { CLAVE_LOG_STATUS_CODE, ((int)response.StatusCode).ToString() },
                        { CLAVE_LOG_MENSAJE, errorContent }
                    });
                return null;
            }

            var pagos = await response.Content.ReadFromJsonAsync<PagosInstalmentosExternoDto>(
                JsonOptions,
                cancellationToken);

            return pagos;
        }
        catch (HttpRequestException ex)
        {
            _loggerEventGrid.Error(
                "Error de red al consultar pagos desde API de conexión externa",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, idContrato },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return null;
        }
        catch (TaskCanceledException ex)
        {
            _loggerEventGrid.Warning(
                "Timeout al consultar pagos desde API de conexión externa",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, idContrato },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return null;
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta de pagos desde API de conexión externa",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, idContrato },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar pagos desde API de conexión externa",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, idContrato },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            return null;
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
