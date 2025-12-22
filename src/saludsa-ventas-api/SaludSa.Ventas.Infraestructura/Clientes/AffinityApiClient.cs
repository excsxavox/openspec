using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Cliente HTTP para consumir directamente la API de Affinity
/// Usa las credenciales de Key Vault (Affinity:Username, Affinity:Password, Affinity:BaseUrl)
/// </summary>
public class AffinityApiClient : IAffinityApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AffinityApiClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private string? _token;

    public AffinityApiClient(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<AffinityApiClient> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        
        // LOG PARA DEBUG: Verificar qué BaseUrl está usando
        var baseUrl = _configuration["Affinity:BaseUrl"];
        _logger.LogWarning("🔍 DEBUG: AffinityApiClient inicializado con BaseUrl desde config: '{BaseUrl}'", baseUrl ?? "NULL");
        _logger.LogWarning("🔍 DEBUG: HttpClient.BaseAddress actual: '{BaseAddress}'", _httpClient.BaseAddress?.ToString() ?? "NULL");
    }

    /// <summary>
    /// Autentica en Affinity y obtiene el token Bearer
    /// </summary>
    private async Task<string?> AutenticarAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var username = _configuration["Affinity:Username"];
            var password = _configuration["Affinity:Password"];

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                _logger.LogError("Credenciales de Affinity no configuradas en Key Vault");
                return null;
            }

            _logger.LogInformation("Autenticando en Affinity con usuario: {Username}", username);

            var credenciales = new
            {
                username = username,
                password = password
            };

            var content = new StringContent(
                JsonSerializer.Serialize(credenciales),
                Encoding.UTF8,
                "application/json");

            // Ruta relativa SIN '/' al inicio (BaseAddress ya termina con '/')
            var response = await _httpClient.PostAsync("user/authenticate", content, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Error al autenticar en Affinity. Status: {StatusCode}", response.StatusCode);
                return null;
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(responseContent, _jsonOptions);

            if (!string.IsNullOrEmpty(tokenResponse?.Token))
            {
                _token = tokenResponse.Token;
                _logger.LogInformation("Autenticación exitosa en Affinity. Token expira en {Expiration} segundos", tokenResponse.Expiration);
                return _token;
            }

            _logger.LogError("No se pudo obtener el token de autenticación de Affinity");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al autenticar en Affinity");
            return null;
        }
    }

    public async Task<List<string>?> ObtenerPlantillasCertificadoAsync(
        int clientTypeId,
        int planId,
        int paymentTypeId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Consultando Affinity directamente - ClientType: {ClientTypeId}, Plan: {PlanId}, PaymentType: {PaymentTypeId}",
                clientTypeId, planId, paymentTypeId);

            // Autenticar si no tenemos token
            if (_token == null)
            {
                var token = await AutenticarAsync(cancellationToken);
                if (token == null)
                {
                    return null;
                }
            }

            // Establecer token de autenticación
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);

            // Construir URL del endpoint de Affinity (ruta relativa, BaseAddress ya incluye /api/)
            var url = $"sales/certificate?client_type_id={clientTypeId}&plan_id={planId}&payment_type_id={paymentTypeId}";

            var response = await _httpClient.GetAsync(url, cancellationToken);

            // Si falla por autenticación, reintentar
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("Token expirado, reautenticando...");
                var token = await AutenticarAsync(cancellationToken);
                if (token == null)
                {
                    return null;
                }
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
                response = await _httpClient.GetAsync(url, cancellationToken);
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Affinity retornó error. Status: {StatusCode}",
                    response.StatusCode);
                return null;
            }

            var contenido = await response.Content.ReadAsStringAsync(cancellationToken);
            var affinityResponse = JsonSerializer.Deserialize<AffinityResponse>(contenido, _jsonOptions);

            if (affinityResponse?.Status != true || affinityResponse.Data?.HtmlContent == null || affinityResponse.Data.HtmlContent.Count == 0)
            {
                _logger.LogWarning("Affinity no retornó plantillas HTML válidas");
                return null;
            }

            _logger.LogInformation(
                "Plantillas obtenidas exitosamente desde Affinity. Total: {Count}",
                affinityResponse.Data.HtmlContent.Count);

            return affinityResponse.Data.HtmlContent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar Affinity directamente");
            return null;
        }
    }

    private class TokenResponse
    {
        public string? Token { get; set; }
        public int Expiration { get; set; }
    }

    // DTOs para parsear la respuesta de Affinity
    private class AffinityResponse
    {
        [JsonPropertyName("status")]
        public bool Status { get; set; }

        [JsonPropertyName("data")]
        public AffinityData? Data { get; set; }

        [JsonPropertyName("error")]
        public object? Error { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }

    private class AffinityData
    {
        [JsonPropertyName("html_content")]
        public List<string> HtmlContent { get; set; } = new();
    }
}

