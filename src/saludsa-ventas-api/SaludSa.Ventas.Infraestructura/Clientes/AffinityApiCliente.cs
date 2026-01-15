using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Cliente HTTP para consumir directamente la API de Affinity
/// Usa las credenciales de Key Vault (Affinity:Username, Affinity:Password, Affinity:BaseUrl)
/// </summary>
public class AffinityApiCliente : IAffinityApiCliente
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AffinityApiCliente> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private string? _token;

    public AffinityApiCliente(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<AffinityApiCliente> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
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

            var authenticateEndpoint = Constantes.Affinity.AuthenticateEndpoint.TrimStart('/');
            var response = await _httpClient.PostAsync(authenticateEndpoint, content, cancellationToken);
            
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
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Consultando Affinity directamente - ClientType: {ClientTypeId}, Plan: {PlanId}, PaymentType: {PaymentTypeId}",
                clientTypeId, planId, paymentTypeId);

            if (_token == null)
            {
                var token = await AutenticarAsync(cancellationToken);
                if (token == null)
                {
                    return null;
                }
            }

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);

            var queryParams = new Dictionary<string, string>
            {
                { "client_type_id", clientTypeId.ToString() },
                { "plan_id", planId.ToString() },
                { "payment_type_id", paymentTypeId.ToString() }
            };
            
            var queryString = string.Join("&", 
                queryParams.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
            var url = $"sales/certificate?{queryString}";

            _logger.LogInformation("URL: {Url}", url);
            var response = await _httpClient.GetAsync(url, cancellationToken);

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
                _logger.LogWarning("Affinity retornó error. Status: {StatusCode}", response.StatusCode);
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

    /// <summary>
    /// Envía una petición POST a un endpoint de Affinity
    /// </summary>
    public async Task<(bool Exitoso, string? JsonRespuesta, string? MensajeError)> EnviarPostAsync(
        string endpoint,
        string jsonBody,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Asegurar autenticación
            if (_token == null)
            {
                var token = await AutenticarAsync(cancellationToken);
                if (token == null)
                {
                    return (false, null, "No se pudo autenticar en Affinity");
                }
            }

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);

            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            var endpointTrimmed = endpoint.TrimStart('/');
            
            _logger.LogInformation("POST a Affinity: {Endpoint}", endpointTrimmed);
            
            var response = await _httpClient.PostAsync(endpointTrimmed, content, cancellationToken);

            // Si falla por autenticación, reintentar
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("Token expirado, reautenticando...");
                var token = await AutenticarAsync(cancellationToken);
                if (token == null)
                {
                    return (false, null, "No se pudo reautenticar en Affinity");
                }
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
                response = await _httpClient.PostAsync(endpointTrimmed, content, cancellationToken);
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            
            _logger.LogInformation("Respuesta de Affinity POST {Endpoint}: Status={StatusCode}, Tamaño={Tamano} bytes", 
                endpoint, response.StatusCode, responseContent.Length);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Affinity POST retornó error. Status: {StatusCode}, Response: {Response}",
                    response.StatusCode, responseContent);
                return (false, responseContent, $"Error HTTP {(int)response.StatusCode}: {response.StatusCode}");
            }

            // Deserializar para verificar status de Affinity
            var resultado = JsonSerializer.Deserialize<AffinityPostResponse>(responseContent, _jsonOptions);

            if (resultado?.Status != true)
            {
                var errorMessage = resultado?.Message ?? "Error desconocido de Affinity";
                _logger.LogWarning("Affinity POST retornó status=false: {Mensaje}", errorMessage);
                return (false, responseContent, errorMessage);
            }

            // Retornar el JSON del Data
            var jsonData = resultado.Data.ValueKind != JsonValueKind.Undefined 
                && resultado.Data.ValueKind != JsonValueKind.Null
                ? resultado.Data.GetRawText()
                : responseContent;

            return (true, jsonData, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar POST a Affinity: {Endpoint}", endpoint);
            return (false, null, ex.Message);
        }
    }

    private class AffinityPostResponse
    {
        [JsonPropertyName("status")]
        public bool Status { get; set; }

        [JsonPropertyName("data")]
        public JsonElement Data { get; set; }

        [JsonPropertyName("error")]
        public JsonElement? Error { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }
}
