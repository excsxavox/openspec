using System.Net.Http.Headers;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de intercambio de tokens OAuth con Microsoft (Entra ID y B2C).
/// </summary>
public class ServicioIntercambioTokenMicrosoft : IServicioIntercambioToken
{
    private readonly IProveedorConfiguracionOAuth _proveedorConfig;
    private readonly HttpClient _httpClient;

    public ServicioIntercambioTokenMicrosoft(
        IProveedorConfiguracionOAuth proveedorConfig,
        IHttpClientFactory httpClientFactory)
    {
        _proveedorConfig = proveedorConfig;
        _httpClient = httpClientFactory.CreateClient("MicrosoftOAuth");
    }

    public async Task<TokenMicrosoftRespuesta> IntercambiarCodigoPorTokenAsync(
        string codigo,
        bool esInterno,
        string redirectUri,
        string? codeVerifier = null)
    {
        var configuracion = await ObtenerConfiguracionOAuthAsync(esInterno);
        var clientId = configuracion.ClientId;
        var clientSecret = configuracion.ClientSecret;
        var tokenEndpoint = configuracion.TokenEndpoint;

        if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(tokenEndpoint))
        {
            throw new InvalidOperationException($"Configuración OAuth {(esInterno ? "Interno" : "Externo")} incompleta");
        }

        var requestBody = ConstruirRequestBody(
            clientId,
            codigo,
            redirectUri,
            esInterno,
            clientSecret,
            codeVerifier);
        var content = new FormUrlEncodedContent(requestBody);

        var tokenResponse = await EnviarSolicitudTokenAsync(tokenEndpoint, content);
        return MapearTokenRespuesta(tokenResponse);
    }

    public async Task<InfoUsuarioMicrosoftRespuesta> ObtenerInfoUsuarioAsync(
        string accessToken,
        bool esInterno)
    {
        // Para usuarios externos (CIAM), intentar obtener del endpoint UserInfo
        // Si falla, retornar info básica (el ID token ya tiene la info necesaria)
        if (!esInterno)
        {
            // El handler debe decodificar el ID token para obtener la información
            // Por ahora retornamos un placeholder que será ignorado
            return new InfoUsuarioMicrosoftRespuesta(
                string.Empty,
                string.Empty,
                string.Empty
            );
        }

        // Para usuarios internos, usar Microsoft Graph
        var userInfoEndpoint = await ObtenerUserInfoEndpointInternoAsync();
        var userInfo = await ObtenerInfoUsuarioInternoAsync(accessToken, userInfoEndpoint);
        return MapearInfoUsuario(userInfo);
    }

    private async Task<ConfiguracionOAuth> ObtenerConfiguracionOAuthAsync(bool esInterno)
    {
        if (esInterno)
        {
            var configuracionInterna = await _proveedorConfig.ObtenerConfiguracionInternaAsync();
            return new ConfiguracionOAuth(
                configuracionInterna.ClientId,
                configuracionInterna.ClientSecret,
                configuracionInterna.TokenEndpoint,
                configuracionInterna.UserInfoEndpoint);
        }

        var configuracionExterna = await _proveedorConfig.ObtenerConfiguracionExternaAsync();
        return new ConfiguracionOAuth(
            configuracionExterna.ClientId,
            configuracionExterna.ClientSecret,
            configuracionExterna.TokenEndpoint,
            configuracionExterna.UserInfoEndpoint);
    }

    private static Dictionary<string, string> ConstruirRequestBody(
        string clientId,
        string codigo,
        string redirectUri,
        bool esInterno,
        string? clientSecret,
        string? codeVerifier)
    {
        var requestBody = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = clientId,
            ["code"] = codigo,
            ["redirect_uri"] = redirectUri,
            ["scope"] = esInterno ? "openid profile email" : "openid profile"
        };

        if (!string.IsNullOrEmpty(clientSecret))
        {
            requestBody["client_secret"] = clientSecret;
        }

        if (!string.IsNullOrEmpty(codeVerifier))
        {
            requestBody["code_verifier"] = codeVerifier;
        }

        return requestBody;
    }

    private async Task<TokenResponseDto> EnviarSolicitudTokenAsync(
        string tokenEndpoint,
        FormUrlEncodedContent content)
    {
        var response = await _httpClient.PostAsync(tokenEndpoint, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Error al intercambiar código: {response.StatusCode}");
        }

        var tokenResponse = JsonSerializer.Deserialize<TokenResponseDto>(responseContent);
        if (tokenResponse == null)
        {
            throw new InvalidOperationException("Respuesta de token inválida");
        }

        return tokenResponse;
    }

    private static TokenMicrosoftRespuesta MapearTokenRespuesta(TokenResponseDto tokenResponse)
    {
        return new TokenMicrosoftRespuesta(
            tokenResponse.access_token ?? throw new InvalidOperationException("Access token no recibido"),
            tokenResponse.token_type ?? "Bearer",
            tokenResponse.expires_in,
            tokenResponse.refresh_token,
            tokenResponse.id_token);
    }

    private async Task<string> ObtenerUserInfoEndpointInternoAsync()
    {
        var userInfoEndpoint = (await _proveedorConfig.ObtenerConfiguracionInternaAsync()).UserInfoEndpoint;
        if (string.IsNullOrEmpty(userInfoEndpoint))
        {
            throw new InvalidOperationException("UserInfoEndpoint no configurado para Interno");
        }

        return userInfoEndpoint;
    }

    private async Task<UserInfoResponseDto> ObtenerInfoUsuarioInternoAsync(
        string accessToken,
        string userInfoEndpoint)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, userInfoEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await _httpClient.SendAsync(request);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Error al obtener info de usuario: {response.StatusCode}");
        }

        var userInfo = JsonSerializer.Deserialize<UserInfoResponseDto>(responseContent);
        if (userInfo == null)
        {
            throw new InvalidOperationException("Respuesta de usuario inválida");
        }

        return userInfo;
    }

    private static InfoUsuarioMicrosoftRespuesta MapearInfoUsuario(UserInfoResponseDto userInfo)
    {
        return new InfoUsuarioMicrosoftRespuesta(
            userInfo.mail ?? userInfo.userPrincipalName ?? userInfo.email ??
            throw new InvalidOperationException("Correo no encontrado en respuesta"),
            userInfo.displayName ?? userInfo.name,
            userInfo.id);
    }

    // DTOs internos para deserialización
    private sealed record TokenResponseDto(
        string? access_token,
        string? token_type,
        int expires_in,
        string? refresh_token,
        string? id_token);

    private sealed record UserInfoResponseDto(
        string? id,
        string? mail,
        string? userPrincipalName,
        string? email,
        string? displayName,
        string? name);

    private sealed record ConfiguracionOAuth(
        string? ClientId,
        string? ClientSecret,
        string? TokenEndpoint,
        string? UserInfoEndpoint);
}
