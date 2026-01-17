using System.Net.Http.Headers;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Http;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de intercambio de tokens OAuth con Microsoft (Entra ID y B2C).
/// </summary>
public class ServicioIntercambioTokenMicrosoft : IServicioIntercambioToken
{
    private readonly IProveedorConfiguracionOAuth _proveedorConfig;
    private readonly HttpClient _httpClient;
    private readonly IAuditoriaPort? _auditoria;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private const string NombreApiExterna = "MicrosoftOAuth";

    public ServicioIntercambioTokenMicrosoft(
        IProveedorConfiguracionOAuth proveedorConfig,
        IHttpClientFactory httpClientFactory,
        IAuditoriaPort? auditoria = null,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _proveedorConfig = proveedorConfig;
        _httpClient = httpClientFactory.CreateClient("MicrosoftOAuth");
        _auditoria = auditoria;
        _httpContextAccessor = httpContextAccessor;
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
        var fechaHoraRequest = DateTime.UtcNow;
        var payloadRequest = await content.ReadAsStringAsync();
        string? responseContent = null;
        System.Net.HttpStatusCode statusCode = System.Net.HttpStatusCode.InternalServerError;

        try
        {
            var response = await _httpClient.PostAsync(tokenEndpoint, content);
            statusCode = response.StatusCode;
            responseContent = await response.Content.ReadAsStringAsync();
            var fechaHoraResponse = DateTime.UtcNow;

            if (!response.IsSuccessStatusCode)
            {
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(tokenEndpoint, "POST", payloadRequest, responseContent, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                throw new InvalidOperationException($"Error al intercambiar código: {response.StatusCode}");
            }

            var tokenResponse = JsonSerializer.Deserialize<TokenResponseDto>(responseContent);
            if (tokenResponse == null)
            {
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(tokenEndpoint, "POST", payloadRequest, responseContent, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                throw new InvalidOperationException("Respuesta de token inválida");
            }

            // Ocultar tokens sensibles en la auditoría
            var responseContentAudit = OcultarTokensEnRespuesta(responseContent);
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(tokenEndpoint, "POST", OcultarSecretsEnRequest(payloadRequest), responseContentAudit, (int)statusCode, fechaHoraRequest, fechaHoraResponse, true));
            return tokenResponse;
        }
        catch (Exception ex)
        {
            var fechaHoraResponse = DateTime.UtcNow;
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(tokenEndpoint, "POST", OcultarSecretsEnRequest(payloadRequest), responseContent ?? ex.Message, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
            throw;
        }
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
        var fechaHoraRequest = DateTime.UtcNow;
        string? responseContent = null;
        System.Net.HttpStatusCode statusCode = System.Net.HttpStatusCode.InternalServerError;

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, userInfoEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await _httpClient.SendAsync(request);
            statusCode = response.StatusCode;
            responseContent = await response.Content.ReadAsStringAsync();
            var fechaHoraResponse = DateTime.UtcNow;

            if (!response.IsSuccessStatusCode)
            {
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(userInfoEndpoint, "GET", null, responseContent, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                throw new InvalidOperationException($"Error al obtener info de usuario: {response.StatusCode}");
            }

            var userInfo = JsonSerializer.Deserialize<UserInfoResponseDto>(responseContent);
            if (userInfo == null)
            {
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(userInfoEndpoint, "GET", null, responseContent, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                throw new InvalidOperationException("Respuesta de usuario inválida");
            }

            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(userInfoEndpoint, "GET", null, responseContent, (int)statusCode, fechaHoraRequest, fechaHoraResponse, true));
            return userInfo;
        }
        catch (Exception ex)
        {
            var fechaHoraResponse = DateTime.UtcNow;
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(userInfoEndpoint, "GET", null, responseContent ?? ex.Message, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
            throw;
        }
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

    private sealed record AuditoriaApiExternaParametros(
        string UrlRequest,
        string MetodoHttp,
        string? PayloadRequest,
        string? PayloadResponse,
        int ResultadoHttp,
        DateTime FechaHoraRequest,
        DateTime FechaHoraResponse,
        bool Exito);

    private void RegistrarAuditoriaApiExterna(AuditoriaApiExternaParametros parametros)
    {
        if (_auditoria == null)
            return;

        try
        {
            var evento = new ApiExternaEvento
            {
                NombreApiExterna = NombreApiExterna,
                UrlRequest = parametros.UrlRequest,
                MetodoHttp = parametros.MetodoHttp,
                PayloadRequest = ObtenerPayloadLimitado(parametros.PayloadRequest),
                PayloadResponse = ObtenerPayloadLimitado(parametros.PayloadResponse),
                ResultadoHttp = parametros.ResultadoHttp,
                FechaHoraRequest = parametros.FechaHoraRequest,
                FechaHoraResponse = parametros.FechaHoraResponse,
                Exito = parametros.Exito
            };

            // Obtener correlacionId y usuario desde HttpContext si está disponible
            if (_httpContextAccessor?.HttpContext != null)
            {
                evento.CorrelacionId = _httpContextAccessor.HttpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();
                evento.Usuario = _httpContextAccessor.HttpContext.User?.Identity?.Name;
                evento.IpCliente = _httpContextAccessor.HttpContext.Connection?.RemoteIpAddress?.ToString();
            }
            else
            {
                evento.CorrelacionId = Guid.NewGuid().ToString();
            }

            _ = _auditoria.RegistrarEventoAsync(evento).ContinueWith(t =>
            {
                if (t.IsFaulted)
                {
                    // Log silencioso - no queremos que la auditoría afecte el flujo principal
                }
            }, TaskContinuationOptions.OnlyOnFaulted);
        }
        catch
        {
            // Fallo silencioso - no queremos que la auditoría afecte el flujo principal
        }
    }

    private static string? ObtenerPayloadLimitado(string? payload)
    {
        if (string.IsNullOrEmpty(payload))
            return null;

        // Limitar tamaño del payload para evitar problemas con Table Storage (máx 1MB por entidad)
        const int maxLength = 50000; // ~50KB para dejar espacio para otros campos
        return payload.Length > maxLength ? string.Concat(payload.AsSpan(0, maxLength), "... [TRUNCADO]") : payload;
    }

    private static string? OcultarSecretsEnRequest(string? payload)
    {
        if (string.IsNullOrEmpty(payload))
            return null;

        // Ocultar client_secret en el request para seguridad
        return payload.Replace("client_secret=", "client_secret=***", StringComparison.OrdinalIgnoreCase);
    }

    private static string? OcultarTokensEnRespuesta(string? payload)
    {
        if (string.IsNullOrEmpty(payload))
            return null;

        try
        {
            var jsonDoc = JsonDocument.Parse(payload);
            var root = jsonDoc.RootElement;
            var dict = new Dictionary<string, object?>();

            foreach (var prop in root.EnumerateObject())
            {
                // Ocultar tokens sensibles pero mantener estructura
                if (prop.Name.Contains("token", StringComparison.OrdinalIgnoreCase))
                {
                    dict[prop.Name] = "***OCULTO***";
                }
                else
                {
                    dict[prop.Name] = prop.Value.GetRawText();
                }
            }

            return JsonSerializer.Serialize(dict);
        }
        catch
        {
            // Si falla el parsing, retornar payload original limitado
            return ObtenerPayloadLimitado(payload);
        }
    }
}
