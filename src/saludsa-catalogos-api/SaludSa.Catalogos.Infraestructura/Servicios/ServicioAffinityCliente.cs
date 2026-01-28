using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Catalogos.Infraestructura.Servicios;

/// <summary>
/// Servicio para comunicación HTTP con API de Affinity
/// </summary>
public class ServicioAffinityCliente : IServicioAffinityCliente
{
    private readonly HttpClient _httpClient;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort? _auditoria;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;
    private readonly AffinityCredencialesOptions _credenciales;
    private readonly JsonSerializerOptions _opcionesJson;
    private string? _token;
    private const string NombreApiExterna = "Affinity";
    private const string KeyUsername = "Username";

    public ServicioAffinityCliente(
        HttpClient httpClient,
        ILoggerPort loggerEventGrid,
        IOptions<AffinityEndpointsOptions> catalogosOptions,
        IOptions<AffinityCredencialesOptions> credencialesOptions,
        IOptions<JsonSerializerOptions>? opcionesJson = null,
        IAuditoriaPort? auditoria = null,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _httpClient = httpClient;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _auditoria = auditoria;
        _httpContextAccessor = httpContextAccessor;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
        _credenciales = credencialesOptions.Value;
        _opcionesJson = opcionesJson?.Value ?? new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
            // No usar PropertyNamingPolicy.CamelCase porque Affinity devuelve propiedades en camelCase
            // pero nuestras clases usan PascalCase, y PropertyNameCaseInsensitive ya maneja esto
        };

        // BaseUrl es validado en Program.cs al inicio de la aplicación
        _httpClient.BaseAddress = new Uri(_credenciales.BaseUrl);
    }

    /// <summary>
    /// Obtiene la configuración de un catálogo de forma segura
    /// </summary>
    private CatalogoConfig ObtenerConfigCatalogo(string nombreCatalogo)
    {
        if (_catalogosConfig.TryGetValue(nombreCatalogo, out var config))
        {
            return config;
        }

        _loggerEventGrid.Error(
            "Catálogo no encontrado en configuración",
            null,
            new Dictionary<string, string>
            {
                { "NombreCatalogo", nombreCatalogo }
            });
        throw new InvalidOperationException(
            $"Catálogo '{nombreCatalogo}' no está configurado en Affinity:Catalogos. " +
            $"Catálogos disponibles: {string.Join(", ", _catalogosConfig.Keys)}");
    }

    public async Task<string> AutenticarAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var credenciales = new
            {
                username = _credenciales.Username,  // Lowercase como requiere Affinity
                password = _credenciales.Password   // Lowercase como requiere Affinity
            };

            var content = new StringContent(
                JsonSerializer.Serialize(credenciales),
                Encoding.UTF8,
                "application/json");

            // Endpoint de autenticación
            var authenticateEndpoint = Constantes.Affinity.AuthenticateEndpoint;
            var url = $"{_httpClient.BaseAddress}{authenticateEndpoint}";
            var respuesta = await _httpClient.PostAsync(url, content, cancellationToken);
            
            var contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);

            if (!respuesta.IsSuccessStatusCode)
            {
                _loggerEventGrid.Error(
                    "Error HTTP al autenticar en Affinity",
                    new InvalidOperationException($"Status: {respuesta.StatusCode}, Respuesta: {contenidoRespuesta}"),
                    new Dictionary<string, string>
                    {
                        { "StatusCode", respuesta.StatusCode.ToString() },
                        { "Url", url },
                        { "Respuesta", contenidoRespuesta },
                        { KeyUsername, _credenciales.Username ?? string.Empty }
                    });
                throw new InvalidOperationException(
                    $"Error al autenticar en Affinity. Status: {respuesta.StatusCode}, Respuesta: {contenidoRespuesta}");
            }

            // Affinity devuelve directamente: {"token":"...", "expiration":3600}
            var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(contenidoRespuesta, _opcionesJson);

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
                    { KeyUsername, _credenciales.Username ?? string.Empty }
                });
            throw new InvalidOperationException(
                $"No se pudo obtener el token de autenticación. Respuesta recibida: {contenidoRespuesta}");
        }
        catch (HttpRequestException ex)
        {
            _loggerEventGrid.Error(
                "Error de conexión al autenticar en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { KeyUsername, _credenciales.Username ?? string.Empty },
                    { "BaseAddress", _httpClient.BaseAddress?.ToString() ?? "N/A" }
                });
            throw;
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta de autenticación de Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { KeyUsername, _credenciales.Username ?? string.Empty }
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
                    { KeyUsername, _credenciales.Username ?? string.Empty }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene un catálogo de Affinity con soporte para múltiples parámetros
    /// Lee la configuración, construye la URL y realiza la petición
    /// Retorna JSON string directamente (más eficiente, sin doble serialización)
    /// </summary>
    public async Task<string> ObtenerCatalogoAsync(
        string nombreCatalogo,
        Dictionary<string, string>? parametros = null,
        CancellationToken cancellationToken = default)
    {
        // Obtener configuración del catálogo
        var config = ObtenerConfigCatalogo(nombreCatalogo);
        var endpoint = config.Ruta;

        // Construir query string con todos los parámetros si existen
        if (parametros != null && parametros.Count > 0)
        {
            // Mapeo especial: para zonificación, Affinity espera id_company pero Redis usa sponsor_id
            var parametrosParaAffinity = new Dictionary<string, string>(parametros);
            if (nombreCatalogo == "zonificacion" && parametrosParaAffinity.TryGetValue("sponsor_id", out var valor))
            {
                parametrosParaAffinity.Remove("sponsor_id");
                parametrosParaAffinity["id_company"] = valor;
            }

            var queryString = string.Join("&",
                parametrosParaAffinity.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
            endpoint = $"{endpoint}?{queryString}";
        }

        return await EjecutarPeticionCatalogoAsync(endpoint, nombreCatalogo, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la petición HTTP al endpoint de Affinity
    /// Retorna el JSON string directamente para máxima eficiencia
    /// </summary>
    private async Task<string> EjecutarPeticionCatalogoAsync(
        string endpoint,
        string nombreCatalogo,
        CancellationToken cancellationToken)
    {
        var fechaHoraRequest = DateTime.UtcNow;
        var fullUrl = $"{_httpClient.BaseAddress}{endpoint}";
        string? contenidoRespuesta = null;
        System.Net.HttpStatusCode statusCode = System.Net.HttpStatusCode.InternalServerError;

        try
        {
            // Asegurar autenticación
            if (_token == null)
            {
                await AutenticarAsync(cancellationToken);
            }

            var respuesta = await _httpClient.GetAsync(fullUrl, cancellationToken);
            statusCode = respuesta.StatusCode;

            // Si falla por autenticación, reintentar
            if (respuesta.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await AutenticarAsync(cancellationToken);
                respuesta = await _httpClient.GetAsync(fullUrl, cancellationToken);
                statusCode = respuesta.StatusCode;
            }

            respuesta.EnsureSuccessStatusCode();

            contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            var fechaHoraResponse = DateTime.UtcNow;

            // Deserializar solo para validar y extraer el Data
            var resultado = JsonSerializer.Deserialize<AffinityRespuestaDinamica>(contenidoRespuesta, _opcionesJson);

            if (resultado?.Status == true && resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Undefined && resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Null)
            {
                var jsonData = resultado.Data.GetRawText();
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "GET", null, jsonData, (int)statusCode, fechaHoraRequest, fechaHoraResponse, true));
                // Retornar el JSON raw del Data (más eficiente, evita doble serialización)
                return jsonData;
            }

            // Retornar array vacío como JSON
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "GET", null, "[]", (int)statusCode, fechaHoraRequest, DateTime.UtcNow, true));
            return "[]";
        }
        catch (Exception ex)
        {
            var fechaHoraResponse = DateTime.UtcNow;
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "GET", null, contenidoRespuesta ?? ex.Message, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
            _loggerEventGrid.Error(
                "Error al obtener catálogo desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { "NombreCatalogo", nombreCatalogo },
                    { "Endpoint", endpoint }
                });
            throw;
        }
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
        var fullUrl = $"{_httpClient.BaseAddress}{endpoint}";
        string? contenidoRespuesta = null;
        System.Net.HttpStatusCode statusCode = System.Net.HttpStatusCode.InternalServerError;

        try
        {
            // Asegurar autenticación
            if (_token == null)
            {
                await AutenticarAsync(cancellationToken);
            }

            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            var respuesta = await _httpClient.PostAsync(fullUrl, content, cancellationToken);
            statusCode = respuesta.StatusCode;

            // Si falla por autenticación, reintentar
            if (respuesta.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await AutenticarAsync(cancellationToken);
                respuesta = await _httpClient.PostAsync(fullUrl, content, cancellationToken);
                statusCode = respuesta.StatusCode;
            }

            contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            var fechaHoraResponse = DateTime.UtcNow;

            if (!respuesta.IsSuccessStatusCode)
            {
                // Intentar extraer el mensaje de error de Affinity del contenido de la respuesta
                var mensajeError = contenidoRespuesta;
                try
                {
                    // Si el contenido es un JSON, intentar extraer el mensaje de error
                    if (!string.IsNullOrWhiteSpace(contenidoRespuesta) && contenidoRespuesta.TrimStart().StartsWith("{"))
                    {
                        var errorJson = JsonSerializer.Deserialize<JsonElement>(contenidoRespuesta, _opcionesJson);
                        
                        // Buscar el mensaje en diferentes propiedades posibles de Affinity
                        if (errorJson.TryGetProperty("errors", out var errorsElement) || 
                            errorJson.TryGetProperty("error", out var errorElement))
                        {
                            // Es un error de validación de Affinity, devolver el JSON completo
                            mensajeError = contenidoRespuesta;
                        }
                        else if (errorJson.TryGetProperty("message", out var messageElement))
                        {
                            var messageValue = messageElement.GetString();
                            // Si el mensaje es un JSON de error de Affinity, usarlo directamente
                            if (!string.IsNullOrWhiteSpace(messageValue) && 
                                messageValue.TrimStart().StartsWith("{") && 
                                (messageValue.Contains("\"errors\"") || messageValue.Contains("\"error\"")))
                            {
                                mensajeError = messageValue;
                            }
                            else if (!string.IsNullOrWhiteSpace(messageValue))
                            {
                                mensajeError = messageValue;
                            }
                            else
                            {
                                // Si el mensaje está vacío pero el contenido tiene estructura de error de Affinity, usar el contenido completo
                                mensajeError = contenidoRespuesta;
                            }
                        }
                        else
                        {
                            // Si no hay mensaje específico pero el contenido es JSON, devolver el contenido completo
                            mensajeError = contenidoRespuesta;
                        }
                    }
                }
                catch
                {
                    // Si no se puede parsear, usar el contenido completo
                    mensajeError = contenidoRespuesta ?? $"Error HTTP {(int)respuesta.StatusCode}: {respuesta.StatusCode}";
                }
                
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "POST", jsonBody, contenidoRespuesta, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                
                // Siempre devolver el contenido completo de Affinity si está disponible y tiene estructura de error
                // Si el mensaje está vacío pero el contenido tiene "errors" o "error", devolver el contenido completo
                if (string.IsNullOrWhiteSpace(mensajeError) || mensajeError == "Error" || mensajeError.StartsWith("Error HTTP"))
                {
                    if (!string.IsNullOrWhiteSpace(contenidoRespuesta) && 
                        contenidoRespuesta.TrimStart().StartsWith("{") &&
                        (contenidoRespuesta.Contains("\"errors\"") || contenidoRespuesta.Contains("\"error\"")))
                    {
                        // El contenido tiene estructura de error de Affinity, usarlo como mensaje
                        mensajeError = contenidoRespuesta;
                    }
                }
                
                return (false, contenidoRespuesta, !string.IsNullOrWhiteSpace(mensajeError) ? mensajeError : contenidoRespuesta ?? $"Error HTTP {(int)respuesta.StatusCode}: {respuesta.StatusCode}");
            }

            // Deserializar para verificar status de Affinity
            var resultado = JsonSerializer.Deserialize<AffinityRespuestaDinamica>(contenidoRespuesta, _opcionesJson);

            if (resultado?.Status != true)
            {
                var errorMessage = resultado?.Message ?? "Error desconocido de Affinity";
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "POST", jsonBody, contenidoRespuesta, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                return (false, contenidoRespuesta, errorMessage);
            }

            // Retornar el JSON del Data
            var jsonData = resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Undefined
                && resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Null
                ? resultado.Data.GetRawText()
                : contenidoRespuesta;

            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "POST", jsonBody, jsonData, (int)statusCode, fechaHoraRequest, fechaHoraResponse, true));
            return (true, jsonData, null);
        }
        catch (Exception ex)
        {
            var fechaHoraResponse = DateTime.UtcNow;
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "POST", jsonBody, contenidoRespuesta ?? ex.Message, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
            _loggerEventGrid.Error(
                "Error al enviar POST a Affinity",
                ex,
                new Dictionary<string, string>
                {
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

    // Clases auxiliares para deserialización

    /// <summary>
    /// Respuesta dinámica de Affinity usando JsonElement para máxima flexibilidad
    /// </summary>
    /// <summary>
    /// DTO para deserialización de respuestas de Affinity API
    /// Las propiedades se asignan durante la deserialización JSON y se usan después
    /// </summary>
    private sealed class AffinityRespuestaDinamica
    {
        [System.Text.Json.Serialization.JsonPropertyName("status")]
        [System.Text.Json.Serialization.JsonInclude]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        public bool Status { get; private set; }

        [System.Text.Json.Serialization.JsonPropertyName("data")]
        [System.Text.Json.Serialization.JsonInclude]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        public System.Text.Json.JsonElement Data { get; private set; }

        [System.Text.Json.Serialization.JsonPropertyName("message")]
        [System.Text.Json.Serialization.JsonInclude]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        public string? Message { get; private set; }
    }

    /// <summary>
    /// DTO para deserialización de token de autenticación de Affinity
    /// La propiedad Token se asigna durante la deserialización JSON y se usa después
    /// </summary>
    private sealed class TokenResponse
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        public string? Token { get; set; }
    }
}
