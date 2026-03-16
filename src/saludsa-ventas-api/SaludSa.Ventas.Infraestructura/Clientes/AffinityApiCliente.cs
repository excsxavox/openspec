using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Utilities;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;
using SaludSa.Ventas.Infraestructura.Constantes;
using ClavesLogging = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using AffinityConstantes = SaludSa.Ventas.Infraestructura.Constantes.AffinityConstantes;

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
    private const string ClaveLogClientTypeId = "ClientTypeId";
    private const string ClaveLogPlanId = "PlanId";
    private const string ClaveLogPaymentTypeId = "PaymentTypeId";
    
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort? _auditoria;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly JsonSerializerOptions _jsonOptions;
    private string? _token;

    /// <summary>
    /// Inicializa el cliente HTTP para la API de Affinity
    /// </summary>
    /// <param name="httpClient">Cliente HTTP; BaseAddress se puede configurar desde Affinity:BaseUrl si es null</param>
    /// <param name="configuration">Configuración para Affinity:Username, Affinity:Password, Affinity:BaseUrl</param>
    /// <param name="loggerEventGrid">Logger para eventos y errores</param>
    /// <param name="auditoria">Puerto opcional para registrar auditoría de llamadas a la API externa</param>
    /// <param name="httpContextAccessor">Acceso opcional al HttpContext para correlación y usuario</param>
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
    /// Autentica en Affinity y obtiene el token Bearer (lanza si falla)
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Token obtenido; asigna también _token y el header Authorization</returns>
    /// <exception cref="InvalidOperationException">Cuando faltan credenciales, la respuesta HTTP falla o no contiene token</exception>
    private async Task<string> AutenticarAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var username = _configuration[AffinityConstantes.ConfigKeyUsername];
            var password = _configuration["Affinity:Password"];

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                throw new InvalidOperationException("Credenciales de Affinity no configuradas");
            }

            var credenciales = new
            {
                username = username,  // Lowercase como requiere Affinity
                password = password   // Lowercase como requiere Affinity
            };

            var content = new StringContent(
                JsonSerializer.Serialize(credenciales),
                Encoding.UTF8,
                "application/json");

            // Endpoint de autenticación
            var authenticateEndpoint = AffinityConstantes.AuthenticateEndpoint;
            var url = $"{_httpClient.BaseAddress}{authenticateEndpoint}";
            var respuesta = await _httpClient.PostAsync(url, content, cancellationToken);
            
            var contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);

            if (!respuesta.IsSuccessStatusCode)
            {
                var mensajeError = $"Error al autenticar en Affinity. Status: {respuesta.StatusCode}";
                if (!string.IsNullOrEmpty(contenidoRespuesta))
                {
                    mensajeError += $", Respuesta: {contenidoRespuesta}";
                }
                else
                {
                    mensajeError += ", Respuesta: (vacía)";
                }
                
                _loggerEventGrid.Error(
                    "Error HTTP al autenticar en Affinity",
                    new InvalidOperationException(mensajeError),
                    new Dictionary<string, string>
                    {
                        { "StatusCode", respuesta.StatusCode.ToString() },
                        { "Url", url },
                        { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                        { "Respuesta", contenidoRespuesta ?? "(vacía)" },
                        { "Username", username ?? string.Empty },
                        { "IsBadGateway", (respuesta.StatusCode == System.Net.HttpStatusCode.BadGateway).ToString() }
                    });
                throw new InvalidOperationException(mensajeError);
            }

            // Affinity devuelve directamente: {"token":"...", "expiration":3600}
            var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(contenidoRespuesta, _jsonOptions);

            if (!string.IsNullOrEmpty(tokenResponse?.Token))
            {
                _token = tokenResponse.Token;
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _token);

                return _token;
            }

            // Si llegamos aquí, la respuesta fue exitosa pero no contiene token
            _loggerEventGrid.Error(
                "No se pudo obtener el token de autenticación",
                new InvalidOperationException($"Respuesta vacía o sin token. Contenido: {contenidoRespuesta}"),
                new Dictionary<string, string>
                {
                    { "Url", url },
                    { "Respuesta", contenidoRespuesta },
                    { "Username", username ?? string.Empty }
                });
            throw new InvalidOperationException(
                $"No se pudo obtener el token de autenticación. Respuesta recibida: {contenidoRespuesta}");
        }
        catch (HttpRequestException ex)
        {
            var url = $"{_httpClient.BaseAddress}{AffinityConstantes.AuthenticateEndpoint}";
            _loggerEventGrid.Error(
                "Error de conexión al autenticar en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.Username, _configuration[AffinityConstantes.ConfigKeyUsername] ?? string.Empty },
                    { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                    { "Url", url },
                    { "ExceptionMessage", ex.Message },
                    { "InnerException", ex.InnerException?.Message ?? "N/A" }
                });
            throw new InvalidOperationException(
                $"Error de conexión al autenticar en Affinity. URL: {url}, Error: {ex.Message}", ex);
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta de autenticación de Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.Username, _configuration[AffinityConstantes.ConfigKeyUsername] ?? string.Empty }
                });
            throw new InvalidOperationException("Error al procesar la respuesta de autenticación de Affinity", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al autenticar en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.Username, _configuration[AffinityConstantes.ConfigKeyUsername] ?? string.Empty }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene las plantillas HTML de certificado desde Affinity para el tipo de cliente, plan y tipo de pago indicados
    /// </summary>
    /// <param name="clientTypeId">Identificador del tipo de cliente en Affinity</param>
    /// <param name="planId">Identificador del plan en Affinity</param>
    /// <param name="paymentTypeId">Identificador del tipo de pago en Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de plantillas HTML o null si falla la autenticación o la respuesta no es válida</returns>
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
                _loggerEventGrid.Error("No se pudo asegurar la autenticación para obtener plantillas de certificado", null, new Dictionary<string, string>
                {
                    { ClaveLogClientTypeId, clientTypeId.ToString() },
                    { ClaveLogPlanId, planId.ToString() },
                    { ClaveLogPaymentTypeId, paymentTypeId.ToString() },
                    { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                    { "TokenNull", (_token == null).ToString() }
                });
                return null;
            }

            var url = ConstruirUrlPlantillasCertificado(clientTypeId, planId, paymentTypeId);
            var fullUrl = $"{_httpClient.BaseAddress}{url}";
            
            _loggerEventGrid.Info("Consultando plantillas de certificado en Affinity", new Dictionary<string, string>
            {
                { ClaveLogClientTypeId, clientTypeId.ToString() },
                { ClaveLogPlanId, planId.ToString() },
                { ClaveLogPaymentTypeId, paymentTypeId.ToString() },
                { "Url", url },
                { ClavesLogging.FullUrl, fullUrl }
            });

            var response = await EjecutarRequestConReintentoAutenticacionAsync(url, cancellationToken);

            if (response == null)
            {
                _loggerEventGrid.Error("La respuesta de Affinity para obtener plantillas es null", null, new Dictionary<string, string>
                {
                    { ClaveLogClientTypeId, clientTypeId.ToString() },
                    { ClaveLogPlanId, planId.ToString() },
                    { ClaveLogPaymentTypeId, paymentTypeId.ToString() },
                    { "Url", url },
                    { ClavesLogging.FullUrl, fullUrl }
                });
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _loggerEventGrid.Error("Error HTTP al obtener plantillas de certificado de Affinity", null, new Dictionary<string, string>
                {
                    { "StatusCode", response.StatusCode.ToString() },
                    { ClaveLogClientTypeId, clientTypeId.ToString() },
                    { ClaveLogPlanId, planId.ToString() },
                    { ClaveLogPaymentTypeId, paymentTypeId.ToString() },
                    { "Url", url },
                    { ClavesLogging.FullUrl, fullUrl },
                    { "ResponseContent", responseContent ?? "(vacía)" }
                });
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
                { ClaveLogClientTypeId, clientTypeId.ToString() },
                { ClaveLogPlanId, planId.ToString() },
                { ClaveLogPaymentTypeId, paymentTypeId.ToString() },
                { "BaseAddress", _httpClient.BaseAddress?.ToString() ?? "N/A" }
            });
            return null;
        }
    }

    /// <summary>
    /// Asegura que existe un token de autenticación válido; autentica si es necesario
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si hay token (o se obtuvo correctamente), false en caso contrario</returns>
    private async Task<bool> AsegurarAutenticacionAsync(CancellationToken cancellationToken)
    {
        if (_token != null)
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(EsquemaAutenticacionBearer, _token);
            return true;
        }

        _loggerEventGrid.Info("Token de autenticación no encontrado, intentando autenticar", new Dictionary<string, string>
        {
            { "BaseAddress", _httpClient.BaseAddress?.ToString() ?? "N/A" }
        });

        try
        {
            await AutenticarAsync(cancellationToken);
            // Si llegamos aquí, la autenticación fue exitosa y _token ya está asignado
            return true;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("No se pudo obtener token de autenticación en AsegurarAutenticacionAsync", ex, new Dictionary<string, string>
            {
                { "BaseAddress", _httpClient.BaseAddress?.ToString() ?? "N/A" },
                { "TokenNull", (_token == null).ToString() }
            });
            return false;
        }
    }

    /// <summary>
    /// Construye la URL de consulta para obtener plantillas de certificado (sales/certificate?client_type_id=...)
    /// </summary>
    /// <param name="clientTypeId">Identificador del tipo de cliente</param>
    /// <param name="planId">Identificador del plan</param>
    /// <param name="paymentTypeId">Identificador del tipo de pago</param>
    /// <returns>Ruta relativa con query string</returns>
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
    /// Ejecuta el request HTTP GET con reintento automático de autenticación si recibe 401
    /// </summary>
    /// <param name="url">Ruta relativa del endpoint</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta HTTP o null si falla la reautenticación</returns>
    private async Task<HttpResponseMessage?> EjecutarRequestConReintentoAutenticacionAsync(
        string url,
        CancellationToken cancellationToken)
    {
        var fullUrl = $"{_httpClient.BaseAddress}{url}";
        
        // Verificar que el header de autorización esté configurado antes de hacer la petición
        if (_httpClient.DefaultRequestHeaders.Authorization == null && _token != null)
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(EsquemaAutenticacionBearer, _token);
        }

        var response = await _httpClient.GetAsync(url, cancellationToken);

        if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
        {
            return response;
        }

        _loggerEventGrid.Info("Recibido 401 Unauthorized, reintentando autenticación", new Dictionary<string, string>
        {
            { "Url", url },
            { "FullUrl", fullUrl },
            { "TokenNull", (_token == null).ToString() }
        });

        // Reintentar autenticación y volver a ejecutar el request
        var token = await AutenticarAsync(cancellationToken);
        if (token == null)
        {
            _loggerEventGrid.Error("No se pudo reautenticar después de recibir 401 Unauthorized", null, new Dictionary<string, string>
            {
                { "Url", url },
                { ClavesLogging.FullUrl, fullUrl }
            });
            return null;
        }

        // Asegurar que el token se asignó correctamente
        if (_token == null)
        {
            _loggerEventGrid.Error("Token obtenido en reintento pero no asignado al campo _token", null, new Dictionary<string, string>
            {
                { "Url", url },
                { ClavesLogging.FullUrl, fullUrl },
                { "TokenLength", token?.Length.ToString() ?? "0" }
            });
            _token = token; // Asignar manualmente como fallback
        }

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(EsquemaAutenticacionBearer, _token);
        return await _httpClient.GetAsync(url, cancellationToken);
    }

    /// <summary>
    /// Valida la respuesta de Affinity y extrae la lista de plantillas HTML del cuerpo JSON
    /// </summary>
    /// <param name="response">Respuesta HTTP ya leída</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de HTML o null si status/data/html_content no son válidos</returns>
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
            _loggerEventGrid.Error("Respuesta de Affinity no contiene plantillas válidas", null, new Dictionary<string, string>
            {
                { "Status", affinityResponse?.Status.ToString() ?? "null" },
                { "DataNull", (affinityResponse?.Data == null).ToString() },
                { "HtmlContentNull", (affinityResponse?.Data?.HtmlContent == null).ToString() },
                { "HtmlContentCount", affinityResponse?.Data?.HtmlContent?.Count.ToString() ?? "0" },
                { "Message", affinityResponse?.Message ?? "N/A" },
                { "ResponseContentLength", contenido.Length.ToString() }
            });
            return null;
        }

        _loggerEventGrid.Info("Plantillas de certificado obtenidas exitosamente", new Dictionary<string, string>
        {
            { "PlantillasCount", affinityResponse.Data.HtmlContent.Count.ToString() }
        });

        return affinityResponse.Data.HtmlContent;
    }

    /// <summary>
    /// DTO para deserialización de token de autenticación de Affinity
    /// La propiedad Token se asigna durante la deserialización JSON y se usa después
    /// Usa exactamente el mismo código que Catalogos
    /// </summary>
    private sealed class TokenResponse
    {
        [SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        public string? Token { get; set; }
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
    /// Envía una petición POST a un endpoint de Affinity (autenticación automática y reintento en 401)
    /// </summary>
    /// <param name="endpoint">Ruta del endpoint (ej. api/sales/property), sin barra inicial</param>
    /// <param name="jsonBody">Cuerpo JSON de la petición</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con éxito, JSON de respuesta (o null) y mensaje de error si falla</returns>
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
            // Asegurar autenticación (AutenticarAsync lanza si falla)
            if (_token == null)
            {
                await AutenticarAsync(cancellationToken);
            }

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(EsquemaAutenticacionBearer, _token);

            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            var endpointTrimmed = endpoint.TrimStart('/');

            var response = await _httpClient.PostAsync(endpointTrimmed, content, cancellationToken);
            statusCode = response.StatusCode;

            // Si falla por autenticación, reintentar (AutenticarAsync lanza si falla)
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await AutenticarAsync(cancellationToken);
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(EsquemaAutenticacionBearer, _token);
                response = await _httpClient.PostAsync(endpointTrimmed, content, cancellationToken);
                statusCode = response.StatusCode;
            }

            responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var fechaHoraResponse = DateTime.UtcNow;

            if (!response.IsSuccessStatusCode)
            {
                // Intentar extraer el mensaje de error de Affinity del responseContent
                var errorHttpMessage = AffinityErrorHelper.ObtenerMensajeErrorAffinity(
                    responseContent,
                    $"Error HTTP {(int)response.StatusCode}: {response.StatusCode}",
                    _jsonOptions);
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
                var errorMessage = AffinityErrorHelper.ObtenerMensajeErrorAffinity(
                    responseContent,
                    resultado?.Message ?? "Error en Affinity",
                    _jsonOptions);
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

    /// <summary>
    /// Registra en el puerto de auditoría el evento de llamada a la API externa (Affinity)
    /// </summary>
    /// <param name="parametros">Datos de la petición, respuesta y resultado</param>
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

    /// <summary>
    /// Trunca el payload a un tamaño máximo para evitar exceder límites de almacenamiento
    /// </summary>
    /// <param name="payload">Texto del request o response</param>
    /// <returns>Mismo texto o truncado con sufijo [TRUNCADO], o null si está vacío</returns>
    private static string? ObtenerPayloadLimitado(string? payload)
    {
        if (string.IsNullOrEmpty(payload))
            return null;

        // Limitar tamaño del payload para evitar problemas con Table Storage (máx 1MB por entidad)
        const int maxLength = 50000; // ~50KB para dejar espacio para otros campos
        return payload.Length > maxLength ? string.Concat(payload.AsSpan(0, maxLength), "... [TRUNCADO]") : payload;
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
