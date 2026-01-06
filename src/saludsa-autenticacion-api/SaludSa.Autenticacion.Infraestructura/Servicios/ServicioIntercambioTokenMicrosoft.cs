using System.Net.Http.Headers;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de intercambio de tokens OAuth con Microsoft (Entra ID y B2C).
/// </summary>
public class ServicioIntercambioTokenMicrosoft : IServicioIntercambioToken
{
    private readonly IProveedorConfiguracionOAuth _proveedorConfig;
    private readonly ILogger<ServicioIntercambioTokenMicrosoft> _logger;
    private readonly HttpClient _httpClient;

    public ServicioIntercambioTokenMicrosoft(
        IProveedorConfiguracionOAuth proveedorConfig,
        ILogger<ServicioIntercambioTokenMicrosoft> logger,
        IHttpClientFactory httpClientFactory)
    {
        _proveedorConfig = proveedorConfig;
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient("MicrosoftOAuth");
    }

    public async Task<TokenMicrosoftRespuesta> IntercambiarCodigoPorTokenAsync(
        string codigo,
        bool esInterno,
        string redirectUri,
        string? codeVerifier = null)
    {
        var config = esInterno 
            ? (await _proveedorConfig.ObtenerConfiguracionInternaAsync()) as dynamic
            : (await _proveedorConfig.ObtenerConfiguracionExternaAsync()) as dynamic;
        
        var clientId = esInterno 
            ? (await _proveedorConfig.ObtenerConfiguracionInternaAsync()).ClientId
            : (await _proveedorConfig.ObtenerConfiguracionExternaAsync()).ClientId;
            
        var clientSecret = esInterno 
            ? (await _proveedorConfig.ObtenerConfiguracionInternaAsync()).ClientSecret
            : (await _proveedorConfig.ObtenerConfiguracionExternaAsync()).ClientSecret;
            
        var tokenEndpoint = esInterno
            ? (await _proveedorConfig.ObtenerConfiguracionInternaAsync()).TokenEndpoint
            : (await _proveedorConfig.ObtenerConfiguracionExternaAsync()).TokenEndpoint;

        if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(tokenEndpoint))
        {
            throw new InvalidOperationException($"Configuración OAuth {(esInterno ? "Interno" : "Externo")} incompleta");
        }

        var requestBody = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = clientId,
            ["code"] = codigo,
            ["redirect_uri"] = redirectUri,
            ["scope"] = esInterno ? "openid profile email" : "openid profile"
        };

        // Agregar client_secret solo si existe
        if (!string.IsNullOrEmpty(clientSecret))
        {
            requestBody["client_secret"] = clientSecret;
        }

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
                var statusCode = response.StatusCode;
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("Error al intercambiar código por token: {StatusCode} - {Content}", 
                        statusCode, responseContent);
                }
                throw new InvalidOperationException($"Error al intercambiar código: {statusCode}");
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
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Excepción al intercambiar código por token: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException("Excepción al intercambiar código por token", ex);
        }
    }

    public async Task<InfoUsuarioMicrosoftRespuesta> ObtenerInfoUsuarioAsync(
        string accessToken,
        bool esInterno)
    {
        // Para usuarios externos (CIAM), intentar obtener del endpoint UserInfo
        // Si falla, retornar info básica (el ID token ya tiene la info necesaria)
        if (!esInterno)
        {
            _logger.LogInformation("Usuario externo (CIAM) - info del usuario vendrá del ID token");
            // El handler debe decodificar el ID token para obtener la información
            // Por ahora retornamos un placeholder que será ignorado
            return new InfoUsuarioMicrosoftRespuesta(
                string.Empty,
                string.Empty,
                string.Empty
            );
        }

        // Para usuarios internos, usar Microsoft Graph
        var userInfoEndpoint = (await _proveedorConfig.ObtenerConfiguracionInternaAsync()).UserInfoEndpoint;

        if (string.IsNullOrEmpty(userInfoEndpoint))
        {
            throw new InvalidOperationException("UserInfoEndpoint no configurado para Interno");
        }

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, userInfoEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                var statusCode = response.StatusCode;
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("Error al obtener info de usuario: {StatusCode} - {Content}", 
                        statusCode, responseContent);
                }
                throw new InvalidOperationException($"Error al obtener info de usuario: {statusCode}");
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
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Excepción al obtener info de usuario: {Mensaje}", mensaje);
            }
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
