using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de intercambio de tokens OAuth con Microsoft (Entra ID y B2C).
/// </summary>
public class ServicioIntercambioTokenMicrosoft : IServicioIntercambioToken
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ServicioIntercambioTokenMicrosoft> _logger;
    private readonly HttpClient _httpClient;

    public ServicioIntercambioTokenMicrosoft(
        IConfiguration configuration,
        ILogger<ServicioIntercambioTokenMicrosoft> logger,
        IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("MicrosoftOAuth");
    }

    public async Task<TokenMicrosoftRespuesta> IntercambiarCodigoPorTokenAsync(
        string codigo,
        bool esInterno,
        string redirectUri,
        string? codeVerifier = null)
    {
        var configPrefix = esInterno ? "OAuth:Interno" : "OAuth:Externo";

        var tenantId = _configuration[$"{configPrefix}:TenantId"] 
            ?? throw new InvalidOperationException($"{configPrefix}:TenantId no configurado");
        var clientId = _configuration[$"{configPrefix}:ClientId"] 
            ?? throw new InvalidOperationException($"{configPrefix}:ClientId no configurado");
        var clientSecret = _configuration[$"{configPrefix}:ClientSecret"] 
            ?? throw new InvalidOperationException($"{configPrefix}:ClientSecret no configurado");

        var tokenEndpoint = esInterno
            ? $"https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token"
            : _configuration[$"{configPrefix}:TokenEndpoint"] 
                ?? throw new InvalidOperationException($"{configPrefix}:TokenEndpoint no configurado");

        var requestBody = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = clientId,
            ["client_secret"] = clientSecret,
            ["code"] = codigo,
            ["redirect_uri"] = redirectUri,
            ["scope"] = esInterno ? "openid profile email" : "openid profile"
        };

        // Agregar code_verifier para PKCE si está disponible
        if (!string.IsNullOrEmpty(codeVerifier))
        {
            requestBody["code_verifier"] = codeVerifier;
            _logger.LogInformation("PKCE: code_verifier incluido en el intercambio de código");
        }

        var content = new FormUrlEncodedContent(requestBody);

        try
        {
            var response = await _httpClient.PostAsync(tokenEndpoint, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Error al intercambiar código por token: {StatusCode} - {Content}", 
                    response.StatusCode, responseContent);
                throw new InvalidOperationException($"Error al intercambiar código: {response.StatusCode}");
            }

            var tokenResponse = JsonSerializer.Deserialize<TokenResponseDto>(responseContent);
            
            if (tokenResponse == null)
            {
                throw new InvalidOperationException("Respuesta de token inválida");
            }

            return new TokenMicrosoftRespuesta(
                tokenResponse.access_token ?? throw new InvalidOperationException("Access token no recibido"),
                tokenResponse.token_type ?? "Bearer",
                tokenResponse.expires_in,
                tokenResponse.refresh_token,
                tokenResponse.id_token
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excepción al intercambiar código por token");
            throw;
        }
    }

    public async Task<InfoUsuarioMicrosoftRespuesta> ObtenerInfoUsuarioAsync(
        string accessToken,
        bool esInterno)
    {
        var userInfoEndpoint = esInterno
            ? "https://graph.microsoft.com/v1.0/me"
            : _configuration["OAuth:Externo:UserInfoEndpoint"] 
                ?? throw new InvalidOperationException("OAuth:Externo:UserInfoEndpoint no configurado");

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, userInfoEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Error al obtener info de usuario: {StatusCode} - {Content}", 
                    response.StatusCode, responseContent);
                throw new InvalidOperationException($"Error al obtener info de usuario: {response.StatusCode}");
            }

            var userInfo = JsonSerializer.Deserialize<UserInfoResponseDto>(responseContent);
            
            if (userInfo == null)
            {
                throw new InvalidOperationException("Respuesta de usuario inválida");
            }

            return new InfoUsuarioMicrosoftRespuesta(
                userInfo.mail ?? userInfo.userPrincipalName ?? userInfo.email ?? 
                    throw new InvalidOperationException("Correo no encontrado en respuesta"),
                userInfo.displayName ?? userInfo.name,
                userInfo.id
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excepción al obtener info de usuario");
            throw;
        }
    }

    // DTOs internos para deserialización
    private record TokenResponseDto(
        string? access_token,
        string? token_type,
        int expires_in,
        string? refresh_token,
        string? id_token);

    private record UserInfoResponseDto(
        string? id,
        string? mail,
        string? userPrincipalName,
        string? email,
        string? displayName,
        string? name);
}
