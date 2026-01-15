using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Catalogos.Infraestructura.Servicios;

/// <summary>
/// Servicio para comunicación HTTP con API de Affinity
/// </summary>
public class ServicioAffinityCliente : IServicioAffinityCliente
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ServicioAffinityCliente> _logger;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;
    private readonly AffinityCredencialesOptions _credenciales;
    private readonly JsonSerializerOptions _opcionesJson;
    private string? _token;

    public ServicioAffinityCliente(
        HttpClient httpClient,
        ILogger<ServicioAffinityCliente> logger,
        IOptions<AffinityEndpointsOptions> catalogosOptions,
        IOptions<AffinityCredencialesOptions> credencialesOptions,
        IOptions<JsonSerializerOptions>? opcionesJson = null)
    {
        _httpClient = httpClient;
        _logger = logger;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
        _credenciales = credencialesOptions.Value;
        _opcionesJson = opcionesJson?.Value ?? new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        // BaseUrl es validado en Program.cs al inicio de la aplicación
        _httpClient.BaseAddress = new Uri(_credenciales.BaseUrl);
        
        _logger.LogInformation("ServicioAffinityCliente inicializado con {Cantidad} catálogos configurados. BaseUrl: {BaseUrl}", 
            _catalogosConfig.Count, _credenciales.BaseUrl);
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
        
        _logger.LogError("Catálogo '{NombreCatalogo}' no encontrado en configuración", nombreCatalogo);
        throw new InvalidOperationException(
            $"Catálogo '{nombreCatalogo}' no está configurado en Affinity:Catalogos. " +
            $"Catálogos disponibles: {string.Join(", ", _catalogosConfig.Keys)}");
    }

    public async Task<string> AutenticarAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Autenticando en Affinity API con usuario: {Username}", _credenciales.Username);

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
            var respuesta = await _httpClient.PostAsync($"{_httpClient.BaseAddress}{authenticateEndpoint}", content, cancellationToken);
            respuesta.EnsureSuccessStatusCode();

            var contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            
            // Affinity devuelve directamente: {"token":"...", "expiration":3600}
            var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(contenidoRespuesta, _opcionesJson);

            if (!string.IsNullOrEmpty(tokenResponse?.Token))
            {
                _token = tokenResponse.Token;
                _httpClient.DefaultRequestHeaders.Authorization = 
                    new AuthenticationHeaderValue("Bearer", _token);
                
                _logger.LogInformation("Autenticación exitosa. Token expira en {Expiration} segundos", tokenResponse.Expiration);
                return _token;
            }

            throw new InvalidOperationException("No se pudo obtener el token de autenticación");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al autenticar en Affinity");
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
        if (parametros != null && parametros.Any())
        {
            // Mapeo especial: para zonificación, Affinity espera id_company pero Redis usa sponsor_id
            var parametrosParaAffinity = new Dictionary<string, string>(parametros);
            if (nombreCatalogo == "zonificacion" && parametrosParaAffinity.ContainsKey("sponsor_id"))
            {
                var valor = parametrosParaAffinity["sponsor_id"];
                parametrosParaAffinity.Remove("sponsor_id");
                parametrosParaAffinity["id_company"] = valor;
                _logger.LogInformation("Mapeando sponsor_id={Valor} a id_company={Valor} para zonificación", valor, valor);
            }
            
            var queryString = string.Join("&", 
                parametrosParaAffinity.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
            endpoint = $"{endpoint}?{queryString}";
            _logger.LogInformation("Llamando a Affinity: {Endpoint}", endpoint);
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
        try
        {
            // Asegurar autenticación
            if (_token == null)
            {
                await AutenticarAsync(cancellationToken);
            }

            var fullUrl = $"{_httpClient.BaseAddress}{endpoint}";
            var respuesta = await _httpClient.GetAsync(fullUrl, cancellationToken);
            
            // Si falla por autenticación, reintentar
            if (respuesta.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("Token expirado, reautenticando...");
                await AutenticarAsync(cancellationToken);
                respuesta = await _httpClient.GetAsync(fullUrl, cancellationToken);
            }

            respuesta.EnsureSuccessStatusCode();

            var contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var tamanoRespuesta = contenidoRespuesta.Length;
                _logger.LogInformation("Respuesta de Affinity para {NombreCatalogo}: Status={StatusCode}, Tamaño={Tamano} bytes", 
                    nombreCatalogo, respuesta.StatusCode, tamanoRespuesta);
            }
            
            // Deserializar solo para validar y extraer el Data
            var resultado = JsonSerializer.Deserialize<AffinityRespuestaDinamica>(contenidoRespuesta, _opcionesJson);

            if (resultado?.Status == true && resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Undefined && resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Null)
            {
                var jsonData = resultado.Data.GetRawText();
                // Retornar el JSON raw del Data (más eficiente, evita doble serialización)
                return jsonData;
            }

            _logger.LogWarning(
                "Respuesta vacía o error para catálogo '{NombreCatalogo}' desde: {Endpoint}. Status={Status}, Data={Data}", 
                nombreCatalogo, endpoint, resultado?.Status, resultado?.Data.ValueKind);
            
            // Retornar array vacío como JSON
            return "[]";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error al obtener catálogo '{NombreCatalogo}' desde: {Endpoint}", 
                nombreCatalogo, endpoint);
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
        try
        {
            // Asegurar autenticación
            if (_token == null)
            {
                await AutenticarAsync(cancellationToken);
            }

            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            var fullUrl = $"{_httpClient.BaseAddress}{endpoint}";
            
            _logger.LogInformation("POST a Affinity: {FullUrl}", fullUrl);
            
            var respuesta = await _httpClient.PostAsync(fullUrl, content, cancellationToken);

            // Si falla por autenticación, reintentar
            if (respuesta.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("Token expirado, reautenticando...");
                await AutenticarAsync(cancellationToken);
                respuesta = await _httpClient.PostAsync(fullUrl, content, cancellationToken);
            }

            var contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var tamanoRespuesta = contenidoRespuesta.Length;
                _logger.LogInformation("Respuesta de Affinity POST {Endpoint}: Status={StatusCode}, Tamaño={Tamano} bytes", 
                    endpoint, respuesta.StatusCode, tamanoRespuesta);
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Affinity POST retornó error. Status: {StatusCode}, Response: {Response}",
                        respuesta.StatusCode, contenidoRespuesta);
                }
                return (false, contenidoRespuesta, $"Error HTTP {(int)respuesta.StatusCode}: {respuesta.StatusCode}");
            }

            // Deserializar para verificar status de Affinity
            var resultado = JsonSerializer.Deserialize<AffinityRespuestaDinamica>(contenidoRespuesta, _opcionesJson);

            if (resultado?.Status != true)
            {
                var errorMessage = resultado?.Message ?? "Error desconocido de Affinity";
                _logger.LogWarning("Affinity POST retornó status=false: {Mensaje}", errorMessage);
                return (false, contenidoRespuesta, errorMessage);
            }

            // Retornar el JSON del Data
            var jsonData = resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Undefined 
                && resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Null
                ? resultado.Data.GetRawText()
                : contenidoRespuesta;

            return (true, jsonData, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar POST a Affinity: {Endpoint}", endpoint);
            return (false, null, ex.Message);
        }
    }

    // Clases auxiliares para deserialización
    
    /// <summary>
    /// Respuesta dinámica de Affinity usando JsonElement para máxima flexibilidad
    /// </summary>
    private class AffinityRespuestaDinamica
    {
        public bool Status { get; set; }
        public System.Text.Json.JsonElement Data { get; set; }
        public System.Text.Json.JsonElement? Error { get; set; }
        public string? Message { get; set; }
    }

    private class TokenResponse
    {
        public string? Token { get; set; }
        public int Expiration { get; set; }
    }
}
