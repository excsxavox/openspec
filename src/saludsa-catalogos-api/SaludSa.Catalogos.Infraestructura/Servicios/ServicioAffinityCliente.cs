using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using ClavesLogging = SaludSa.Catalogos.Infraestructura.Constantes.ClavesLogging;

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
                        { ClavesLogging.StatusCode, respuesta.StatusCode.ToString() },
                        { ClavesLogging.Url, url },
                        { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                        { ClavesLogging.Respuesta, contenidoRespuesta ?? "(vacía)" },
                        { KeyUsername, _credenciales.Username ?? string.Empty },
                        { ClavesLogging.IsBadGateway, (respuesta.StatusCode == System.Net.HttpStatusCode.BadGateway).ToString() }
                    });
                throw new InvalidOperationException(mensajeError);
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
            var url = $"{_httpClient.BaseAddress}{Constantes.Affinity.AuthenticateEndpoint}";
            _loggerEventGrid.Error(
                "Error de conexión al autenticar en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { KeyUsername, _credenciales.Username ?? string.Empty },
                    { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                    { ClavesLogging.Url, url },
                    { ClavesLogging.ExceptionMessage, ex.Message },
                    { ClavesLogging.InnerException, ex.InnerException?.Message ?? "N/A" }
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
        catch (HttpRequestException httpEx) when (statusCode == System.Net.HttpStatusCode.NotFound)
        {
            var fechaHoraResponse = DateTime.UtcNow;
            var mensajeError = $"Error HTTP 404: NotFound. URL: {fullUrl}";
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "GET", null, contenidoRespuesta ?? mensajeError, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
            _loggerEventGrid.Error(
                "Error 404 al obtener catálogo desde Affinity",
                httpEx,
                new Dictionary<string, string>
                {
                    { "NombreCatalogo", nombreCatalogo },
                    { ClavesLogging.Endpoint, endpoint },
                    { ClavesLogging.FullUrl, fullUrl },
                    { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                    { ClavesLogging.StatusCode, ((int)statusCode).ToString() },
                    { ClavesLogging.ContenidoRespuesta, contenidoRespuesta ?? "N/A" }
                });
            throw new InvalidOperationException(mensajeError, httpEx);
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
                    { ClavesLogging.NombreCatalogo, nombreCatalogo },
                    { ClavesLogging.Endpoint, endpoint },
                    { ClavesLogging.FullUrl, fullUrl },
                    { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                    { ClavesLogging.StatusCode, ((int)statusCode).ToString() }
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
            // Logging detallado antes de la petición
            _loggerEventGrid.Info(
                "Enviando POST a Affinity",
                new Dictionary<string, string>
                {
                    { ClavesLogging.Endpoint, endpoint },
                    { ClavesLogging.FullUrl, fullUrl },
                    { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                    { ClavesLogging.JsonBodyPreview, jsonBody.Length > 500 ? string.Concat(jsonBody.AsSpan(0, 500), "...") : jsonBody }
                });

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
                _loggerEventGrid.Warning("Autenticación fallida, reintentando...");
                await AutenticarAsync(cancellationToken);
                respuesta = await _httpClient.PostAsync(fullUrl, content, cancellationToken);
                statusCode = respuesta.StatusCode;
            }

            contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            var fechaHoraResponse = DateTime.UtcNow;

            // Logging detallado de la respuesta
            _loggerEventGrid.Info(
                "Respuesta recibida de Affinity",
                new Dictionary<string, string>
                {
                    { ClavesLogging.StatusCode, ((int)statusCode).ToString() },
                    { ClavesLogging.Status, statusCode.ToString() },
                    { ClavesLogging.FullUrl, fullUrl },
                    { "ResponsePreview", contenidoRespuesta?.Length > 500 ? string.Concat(contenidoRespuesta.AsSpan(0, 500), "...") : contenidoRespuesta ?? "N/A" }
                });

            if (!respuesta.IsSuccessStatusCode)
            {
                var mensajeError = AffinityErrorHelper.ObtenerMensajeErrorAffinity(
                    contenidoRespuesta,
                    $"Error HTTP {(int)respuesta.StatusCode}: {respuesta.StatusCode}",
                    _opcionesJson);
                
                _loggerEventGrid.Error(
                    "Error HTTP al enviar POST a Affinity",
                    null,
                    new Dictionary<string, string>
                    {
                        { ClavesLogging.Endpoint, endpoint },
                        { ClavesLogging.FullUrl, fullUrl },
                        { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                        { ClavesLogging.StatusCode, ((int)statusCode).ToString() },
                        { ClavesLogging.Status, statusCode.ToString() },
                        { "MensajeError", mensajeError },
                        { ClavesLogging.ContenidoRespuesta, contenidoRespuesta ?? "N/A" },
                        { ClavesLogging.JsonBodyPreview, jsonBody.Length > 500 ? string.Concat(jsonBody.AsSpan(0, 500), "...") : jsonBody }
                    });
                
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "POST", jsonBody, contenidoRespuesta, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                return (false, contenidoRespuesta, mensajeError);
            }

            // Deserializar para verificar status de Affinity
            if (string.IsNullOrWhiteSpace(contenidoRespuesta))
            {
                throw new InvalidOperationException("La respuesta de Affinity está vacía o es null");
            }
            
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
        catch (HttpRequestException httpEx)
        {
            var fechaHoraResponse = DateTime.UtcNow;
            var mensajeError = $"Error HTTP al enviar POST a Affinity. URL: {fullUrl}, Status: {statusCode}, Error: {httpEx.Message}";
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "POST", jsonBody, contenidoRespuesta ?? httpEx.Message, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
            _loggerEventGrid.Error(
                "Error HTTP al enviar POST a Affinity",
                httpEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.Endpoint, endpoint },
                    { ClavesLogging.FullUrl, fullUrl },
                    { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                    { ClavesLogging.StatusCode, ((int)statusCode).ToString() },
                    { ClavesLogging.Status, statusCode.ToString() },
                    { "ExceptionMessage", httpEx.Message },
                    { "InnerException", httpEx.InnerException?.Message ?? "N/A" },
                    { "ContenidoRespuesta", contenidoRespuesta ?? "N/A" },
                    { "JsonBodyPreview", jsonBody?.Length > 500 ? string.Concat(jsonBody.AsSpan(0, 500), "...") : jsonBody ?? "N/A" }
                });
            return (false, contenidoRespuesta, mensajeError);
        }
        catch (Exception ex)
        {
            var fechaHoraResponse = DateTime.UtcNow;
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "POST", jsonBody, contenidoRespuesta ?? ex.Message, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
            _loggerEventGrid.Error(
                "Error inesperado al enviar POST a Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.Endpoint, endpoint },
                    { ClavesLogging.FullUrl, fullUrl },
                    { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" },
                    { ClavesLogging.StatusCode, ((int)statusCode).ToString() },
                    { "ExceptionMessage", ex.Message },
                    { "InnerException", ex.InnerException?.Message ?? "N/A" },
                    { "ContenidoRespuesta", contenidoRespuesta ?? "N/A" }
                });
            return (false, contenidoRespuesta, ex.Message);
        }
    }

    /// <summary>
    /// Obtiene las plantillas HTML de certificado desde Affinity
    /// </summary>
    public async Task<List<string>?> ObtenerPlantillasCertificadoAsync(
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken = default)
    {
        var fechaHoraRequest = DateTime.UtcNow;
        var queryParams = new Dictionary<string, string>
        {
            { "client_type_id", clientTypeId.ToString() },
            { "plan_id", planId.ToString() },
            { "payment_type_id", paymentTypeId.ToString() }
        };
        
        var queryString = string.Join("&", 
            queryParams.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
        
        // Nota: El BaseAddress ya incluye /api, por lo que el endpoint debe ser /sales/certificate (sin /api)
        var endpoint = $"/sales/certificate?{queryString}";
        var fullUrl = $"{_httpClient.BaseAddress}{endpoint}";
        string? contenidoRespuesta = null;
        System.Net.HttpStatusCode statusCode = System.Net.HttpStatusCode.InternalServerError;

        // Log inicial con los parámetros que se van a enviar
        _loggerEventGrid.Info(
            "Iniciando consulta de plantillas de certificado a Affinity",
            new Dictionary<string, string>
            {
                { ClavesLogging.ClientTypeId, clientTypeId.ToString() },
                { ClavesLogging.PlanId, planId.ToString() },
                { ClavesLogging.PaymentTypeId, paymentTypeId.ToString() },
                { ClavesLogging.QueryString, queryString },
                { ClavesLogging.Endpoint, endpoint },
                { ClavesLogging.FullUrl, fullUrl },
                { ClavesLogging.BaseAddress, _httpClient.BaseAddress?.ToString() ?? "N/A" }
            });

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

            contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            var fechaHoraResponse = DateTime.UtcNow;

            // Log de la respuesta HTTP recibida
            _loggerEventGrid.Info(
                "Respuesta HTTP recibida de Affinity para plantillas de certificado",
                new Dictionary<string, string>
                {
                    { ClavesLogging.StatusCode, ((int)statusCode).ToString() },
                    { ClavesLogging.Status, statusCode.ToString() },
                    { "IsSuccessStatusCode", respuesta.IsSuccessStatusCode.ToString() },
                    { "ResponseContentLength", contenidoRespuesta?.Length.ToString() ?? "0" },
                    { "ResponsePreview", contenidoRespuesta?.Length > 500 
                        ? string.Concat(contenidoRespuesta.AsSpan(0, 500), "...") 
                        : contenidoRespuesta ?? "N/A" }
                });

            if (!respuesta.IsSuccessStatusCode)
            {
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "GET", null, contenidoRespuesta, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                _loggerEventGrid.Error(
                    "Error HTTP al obtener plantillas de certificado desde Affinity",
                    null,
                    new Dictionary<string, string>
                    {
                        { "ClientTypeId", clientTypeId.ToString() },
                        { "PlanId", planId.ToString() },
                        { "PaymentTypeId", paymentTypeId.ToString() },
                        { "Endpoint", endpoint },
                        { ClavesLogging.FullUrl, fullUrl },
                        { ClavesLogging.StatusCode, ((int)statusCode).ToString() },
                        { ClavesLogging.Status, statusCode.ToString() },
                        { "ContenidoRespuesta", contenidoRespuesta ?? "N/A" }
                    });
                return null;
            }

            // Deserializar respuesta de Affinity
            if (string.IsNullOrWhiteSpace(contenidoRespuesta))
            {
                throw new InvalidOperationException("La respuesta de Affinity para plantillas está vacía o es null");
            }
            
            var resultado = JsonSerializer.Deserialize<AffinityRespuestaPlantillas>(contenidoRespuesta, _opcionesJson);

            // Log detallado de la deserialización
            _loggerEventGrid.Info(
                "Respuesta de Affinity deserializada",
                new Dictionary<string, string>
                {
                    { "ResultadoNull", (resultado == null).ToString() },
                    { "Status", resultado?.Status.ToString() ?? "null" },
                    { "Message", resultado?.Message ?? "N/A" },
                    { "DataNull", (resultado?.Data == null).ToString() },
                    { "HtmlContentNull", (resultado?.Data?.HtmlContent == null).ToString() },
                    { "HtmlContentCount", resultado?.Data?.HtmlContent?.Count.ToString() ?? "0" }
                });

            if (resultado?.Status != true || resultado.Data?.HtmlContent == null || resultado.Data.HtmlContent.Count == 0)
            {
                RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "GET", null, contenidoRespuesta, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
                _loggerEventGrid.Error(
                    "Respuesta de Affinity no contiene plantillas válidas",
                    null,
                    new Dictionary<string, string>
                    {
                        { "ClientTypeId", clientTypeId.ToString() },
                        { "PlanId", planId.ToString() },
                        { "PaymentTypeId", paymentTypeId.ToString() },
                        { ClavesLogging.FullUrl, fullUrl },
                        { "Status", resultado?.Status.ToString() ?? "null" },
                        { "DataNull", (resultado?.Data == null).ToString() },
                        { "HtmlContentNull", (resultado?.Data?.HtmlContent == null).ToString() },
                        { "HtmlContentCount", resultado?.Data?.HtmlContent?.Count.ToString() ?? "0" },
                        { "Message", resultado?.Message ?? "N/A" },
                        { "ResponseContentLength", contenidoRespuesta?.Length.ToString() ?? "0" },
                        { "ResponseContent", contenidoRespuesta ?? "N/A" }
                    });
                return null;
            }

            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "GET", null, contenidoRespuesta, (int)statusCode, fechaHoraRequest, fechaHoraResponse, true));
            _loggerEventGrid.Info(
                "Plantillas de certificado obtenidas exitosamente",
                new Dictionary<string, string>
                {
                    { "PlantillasCount", resultado.Data.HtmlContent.Count.ToString() }
                });

            return resultado.Data.HtmlContent;
        }
        catch (Exception ex)
        {
            var fechaHoraResponse = DateTime.UtcNow;
            RegistrarAuditoriaApiExterna(new AuditoriaApiExternaParametros(fullUrl, "GET", null, contenidoRespuesta ?? ex.Message, (int)statusCode, fechaHoraRequest, fechaHoraResponse, false));
            _loggerEventGrid.Error(
                "Error al obtener plantillas de certificado desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { "ClientTypeId", clientTypeId.ToString() },
                    { "PlanId", planId.ToString() },
                    { "PaymentTypeId", paymentTypeId.ToString() },
                    { "Endpoint", endpoint },
                    { ClavesLogging.FullUrl, fullUrl },
                    { ClavesLogging.StatusCode, ((int)statusCode).ToString() }
                });
            return null;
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

    /// <summary>
    /// DTO para deserialización de respuesta de plantillas de certificado de Affinity
    /// </summary>
    private sealed class AffinityRespuestaPlantillas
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
        public AffinityDataPlantillas? Data { get; private set; }

        [System.Text.Json.Serialization.JsonPropertyName("message")]
        [System.Text.Json.Serialization.JsonInclude]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        public string? Message { get; private set; }
    }

    /// <summary>
    /// DTO para deserialización del data de plantillas de certificado
    /// </summary>
    private sealed class AffinityDataPlantillas
    {
        [System.Text.Json.Serialization.JsonPropertyName("html_content")]
        [System.Text.Json.Serialization.JsonInclude]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Major Code Smell",
            "S1144:Unused private types or members should be removed",
            Justification = "Propiedad usada por JsonSerializer.Deserialize al deserializar la respuesta de Affinity.")]
        public List<string>? HtmlContent { get; private set; }
    }


}
