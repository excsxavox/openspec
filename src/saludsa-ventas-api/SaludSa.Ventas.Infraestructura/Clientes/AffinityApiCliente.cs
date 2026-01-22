using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Utilities;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Cliente HTTP para consumir directamente la API de Affinity
/// Usa las credenciales de Key Vault (Affinity:Username, Affinity:Password, Affinity:BaseUrl)
/// </summary>
public class AffinityApiCliente : IAffinityApiCliente
{
    private const string EsquemaAutenticacionBearer = "Bearer";
    private const string NombreApiExterna = "Affinity";
    private const string SeparadorRutaUri = "/";
    
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort? _auditoria;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly JsonSerializerOptions _jsonOptions;
    private string? _token;

    public AffinityApiCliente(
        HttpClient httpClient,
        IConfiguration configuration,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort? auditoria = null,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
        _httpContextAccessor = httpContextAccessor;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        
        // Configurar BaseAddress desde Key Vault si no está configurado
        // Igual que hace ServicioAffinityCliente en Catálogos
        if (_httpClient.BaseAddress == null)
        {
            var baseUrl = _configuration["Affinity:BaseUrl"];
            if (!string.IsNullOrEmpty(baseUrl))
            {
                var uriBuilder = new UriBuilder(baseUrl);
                if (!uriBuilder.Path.EndsWith(SeparadorRutaUri, StringComparison.Ordinal))
                {
                    uriBuilder.Path += SeparadorRutaUri;
                }
                _httpClient.BaseAddress = uriBuilder.Uri;
            }
        }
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
                return null;
            }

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
                _loggerEventGrid.Error("Error al autenticar en Affinity", null, new Dictionary<string, string>
                {
                    { "StatusCode", response.StatusCode.ToString() }
                });
                return null;
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(responseContent, _jsonOptions);
            var tokenObtenido = tokenResponse?.ObtenerToken();

            if (!string.IsNullOrEmpty(tokenObtenido))
            {
                _token = tokenObtenido;
                return _token;
            }

            _loggerEventGrid.Error("No se pudo obtener el token de autenticación de Affinity", null, new Dictionary<string, string>());
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al autenticar en Affinity", ex, new Dictionary<string, string>
            {
                { "ExceptionType", ex.GetType().Name },
                { "ExceptionMessage", ex.Message }
            });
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
            if (!await AsegurarAutenticacionAsync(cancellationToken))
            {
                return null;
            }

            var url = ConstruirUrlPlantillasCertificado(clientTypeId, planId, paymentTypeId);
            var response = await EjecutarRequestConReintentoAutenticacionAsync(url, cancellationToken);

            if (response == null || !response.IsSuccessStatusCode)
            {
                return null;
            }

            return await ValidarYExtraerPlantillasAsync(response, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar Affinity directamente", ex, new Dictionary<string, string>
            {
                { "ExceptionType", ex.GetType().Name },
                { "ExceptionMessage", ex.Message },
                { "ClientTypeId", clientTypeId.ToString() },
                { "PlanId", planId.ToString() },
                { "PaymentTypeId", paymentTypeId.ToString() }
            });
            return null;
        }
    }

    /// <summary>
    /// Asegura que existe un token de autenticación válido
    /// </summary>
    private async Task<bool> AsegurarAutenticacionAsync(CancellationToken cancellationToken)
    {
        if (_token != null)
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(EsquemaAutenticacionBearer, _token);
            return true;
        }

        var token = await AutenticarAsync(cancellationToken);
        if (token == null)
        {
            return false;
        }

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(EsquemaAutenticacionBearer, _token);
        return true;
    }

    /// <summary>
    /// Construye la URL para obtener plantillas de certificado
    /// </summary>
    private static string ConstruirUrlPlantillasCertificado(long clientTypeId, long planId, long paymentTypeId)
    {
        var queryParams = new Dictionary<string, string>
        {
            { "client_type_id", clientTypeId.ToString() },
            { "plan_id", planId.ToString() },
            { "payment_type_id", paymentTypeId.ToString() }
        };
        
        var queryString = string.Join("&", 
            queryParams.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
        
        return $"sales/certificate?{queryString}";
    }

    /// <summary>
    /// Ejecuta el request HTTP con reintento automático de autenticación si es necesario
    /// </summary>
    private async Task<HttpResponseMessage?> EjecutarRequestConReintentoAutenticacionAsync(
        string url,
        CancellationToken cancellationToken)
    {
        var response = await _httpClient.GetAsync(url, cancellationToken);

        if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
        {
            return response;
        }

        // Reintentar autenticación y volver a ejecutar el request
        var token = await AutenticarAsync(cancellationToken);
        if (token == null)
        {
            return null;
        }

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(EsquemaAutenticacionBearer, _token);
        return await _httpClient.GetAsync(url, cancellationToken);
    }

    /// <summary>
    /// Valida la respuesta de Affinity y extrae las plantillas HTML
    /// </summary>
    private async Task<List<string>?> ValidarYExtraerPlantillasAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var contenido = await response.Content.ReadAsStringAsync(cancellationToken);
        var affinityResponse = JsonSerializer.Deserialize<AffinityResponse>(contenido, _jsonOptions);

        if (affinityResponse?.Status != true || 
            affinityResponse.Data?.HtmlContent == null || 
            affinityResponse.Data.HtmlContent.Count == 0)
        {
            return null;
        }

        return affinityResponse.Data.HtmlContent;
    }

    /// <summary>
    /// DTO para deserialización de token de autenticación de Affinity
    /// La propiedad Token se asigna durante la deserialización JSON y se usa después
    /// </summary>
    private sealed class TokenResponse
    {
        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        [JsonPropertyName("token")]
        [JsonInclude]
        public string? Token { get; private set; }
        
        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad alternativa para tokens con formato access_token.")]
        [JsonPropertyName("access_token")]
        [JsonInclude]
        public string? AccessToken { get; private set; }
        
        /// <summary>
        /// Obtiene el token disponible (Token o AccessToken)
        /// </summary>
        public string? ObtenerToken() => Token ?? AccessToken;
    }

    private sealed class AffinityResponse
    {
        [JsonPropertyName("status")]
        [JsonInclude]
        public bool Status { get; private set; }

        [JsonPropertyName("data")]
        [JsonInclude]
        public AffinityData? Data { get; private set; }

        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        [JsonPropertyName("error")]
        [JsonInclude]
        public object? Error { get; private set; }

        [JsonPropertyName("message")]
        [JsonInclude]
        public string? Message { get; private set; }
    }

    private sealed class AffinityData
    {
        [JsonPropertyName("html_content")]
        [JsonInclude]
        public List<string>? HtmlContent { get; private set; }
    }

    /// <summary>
    /// Envía una petición POST a un endpoint de Affinity
    /// </summary>
    public async Task<(bool Exitoso, string? JsonRespuesta, string? MensajeError)> EnviarPostAsync(
        string endpoint,
        string jsonBody,
        CancellationToken cancellationToken = default)
    {
        var fechaHoraRequest = DateTime.UtcNow;
        var urlRequest = $"{_httpClient.BaseAddress}{endpoint.TrimStart('/')}";
        string? responseContent = null;
        System.Net.HttpStatusCode statusCode = System.Net.HttpStatusCode.InternalServerError;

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

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(EsquemaAutenticacionBearer, _token);

            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            var endpointTrimmed = endpoint.TrimStart('/');
            
            var response = await _httpClient.PostAsync(endpointTrimmed, content, cancellationToken);
            statusCode = response.StatusCode;

            // Si falla por autenticación, reintentar
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                var token = await AutenticarAsync(cancellationToken);
                if (token == null)
                {
                    return (false, null, "No se pudo reautenticar en Affinity");
                }
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(EsquemaAutenticacionBearer, _token);
                response = await _httpClient.PostAsync(endpointTrimmed, content, cancellationToken);
                statusCode = response.StatusCode;
            }

            responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var fechaHoraResponse = DateTime.UtcNow;

            if (!response.IsSuccessStatusCode)
            {
                // Intentar extraer el mensaje de error de Affinity del responseContent
                var errorHttpMessage = ExtraerMensajeErrorAffinity(responseContent) 
                    ?? $"Error HTTP {(int)response.StatusCode}: {response.StatusCode}";
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(urlRequest, "POST", jsonBody, responseContent, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                return (false, responseContent, errorHttpMessage);
            }

            // Deserializar para verificar status de Affinity
            var resultado = JsonSerializer.Deserialize<AffinityPostResponse>(responseContent, _jsonOptions);

            if (resultado?.Status != true)
            {
                // Log detallado para diagnóstico
                _loggerEventGrid.Error("Error de Affinity - Request y Respuesta", null, new Dictionary<string, string>
                {
                    { "RequestEnviado", jsonBody.Length > 2000 ? jsonBody.Substring(0, 2000) : jsonBody },
                    { "RespuestaCompleta", responseContent.Length > 2000 ? responseContent.Substring(0, 2000) : responseContent }
                });
                
                // Devolver el mensaje exacto de Affinity (message o error)
                var errorMessage = ExtraerMensajeErrorDeRespuesta(resultado, responseContent);
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(urlRequest, "POST", jsonBody, responseContent, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                return (false, responseContent, errorMessage);
            }

            // Retornar el JSON del Data
            var jsonData = resultado.Data.ValueKind != JsonValueKind.Undefined 
                && resultado.Data.ValueKind != JsonValueKind.Null
                ? resultado.Data.GetRawText()
                : responseContent;

            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(urlRequest, "POST", jsonBody, jsonData, (int)statusCode, fechaHoraRequest, fechaHoraResponse, true));
            return (true, jsonData, null);
        }
        catch (Exception ex)
        {
            var fechaHoraResponse = DateTime.UtcNow;
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(urlRequest, "POST", jsonBody, responseContent ?? ex.Message, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
            _loggerEventGrid.Error("Error al enviar POST a Affinity", ex, new Dictionary<string, string>
            {
                { "ExceptionType", ex.GetType().Name },
                { "ExceptionMessage", ex.Message },
                { "Endpoint", endpoint }
            });
            return (false, null, ex.Message);
        }
    }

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
                    _loggerEventGrid.Error("Error al registrar auditoría de API externa", t.Exception, new Dictionary<string, string>
                    {
                        { "UrlRequest", parametros.UrlRequest }
                    });
                }
            }, TaskContinuationOptions.OnlyOnFaulted);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear evento de auditoría de API externa", ex, new Dictionary<string, string>
            {
                { "UrlRequest", parametros.UrlRequest }
            });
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

    /// <summary>
    /// Extrae el mensaje de error de una respuesta JSON de Affinity (para errores HTTP)
    /// Prioriza error.message (mensaje detallado) sobre message (mensaje genérico)
    /// </summary>
    private static string? ExtraerMensajeErrorAffinity(string? responseContent)
    {
        if (string.IsNullOrEmpty(responseContent))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(responseContent);
            var root = doc.RootElement;

            // Primero: intentar obtener error.message (mensaje detallado)
            if (root.TryGetProperty("error", out var errorElement) &&
                errorElement.ValueKind == JsonValueKind.Object)
            {
                if (errorElement.TryGetProperty("message", out var errorMessage) &&
                    errorMessage.ValueKind == JsonValueKind.String)
                {
                    var mensaje = errorMessage.GetString();
                    if (!string.IsNullOrEmpty(mensaje))
                        return mensaje;
                }
            }

            // Segundo: intentar obtener el campo "message" del nivel raíz
            if (root.TryGetProperty("message", out var messageElement) && 
                messageElement.ValueKind == JsonValueKind.String)
            {
                var message = messageElement.GetString();
                if (!string.IsNullOrEmpty(message))
                    return message;
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Extrae el mensaje de error de la respuesta deserializada de Affinity
    /// Prioriza error.message (mensaje detallado) sobre message (mensaje genérico)
    /// </summary>
    private static string ExtraerMensajeErrorDeRespuesta(AffinityPostResponse? resultado, string responseContent)
    {
        // Primero intentar obtener el mensaje detallado de error.message
        if (resultado?.Error.HasValue == true && 
            resultado.Error.Value.ValueKind == JsonValueKind.Object)
        {
            if (resultado.Error.Value.TryGetProperty("message", out var errorMessage) &&
                errorMessage.ValueKind == JsonValueKind.String)
            {
                var mensaje = errorMessage.GetString();
                if (!string.IsNullOrEmpty(mensaje))
                {
                    return mensaje;
                }
            }
        }

        // Fallback: usar el campo message del nivel raíz
        if (!string.IsNullOrEmpty(resultado?.Message))
        {
            return resultado.Message;
        }

        // Último fallback: intentar extraer de responseContent
        return ExtraerMensajeErrorAffinity(responseContent) ?? "Error en Affinity";
    }

    private sealed class AffinityPostResponse
    {
        [JsonPropertyName("status")]
        [JsonInclude]
        public bool Status { get; private set; }

        [JsonPropertyName("data")]
        [JsonInclude]
        public JsonElement Data { get; private set; }

        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        [JsonPropertyName("error")]
        [JsonInclude]
        public JsonElement? Error { get; private set; }

        [JsonPropertyName("message")]
        [JsonInclude]
        public string? Message { get; private set; }
    }
}
