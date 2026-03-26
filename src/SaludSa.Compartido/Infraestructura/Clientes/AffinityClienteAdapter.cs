using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Constantes;

namespace SaludSa.Compartido.Infraestructura.Clientes;

/// <summary>
/// Adaptador para comunicación HTTP con API de Affinity
/// Implementa arquitectura hexagonal - adaptador de infraestructura que implementa el puerto
/// </summary>
public class AffinityClienteAdapter : IAffinityClientePort
{
    private readonly HttpClient _httpClient;
    private readonly AffinityClienteOptions _opciones;
    private readonly JsonSerializerOptions _jsonOptions;
    private string? _token;

    /// <summary>
    /// Inicializa el adaptador de Affinity
    /// </summary>
    public AffinityClienteAdapter(
        HttpClient httpClient,
        IOptions<AffinityClienteOptions> opciones)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _opciones = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));
        
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        // Configurar BaseAddress desde opciones (igual que Ventas: URL base con trailing slash)
        if (string.IsNullOrWhiteSpace(_opciones.BaseUrl))
        {
            throw new InvalidOperationException(
                "AffinityClienteOptions.BaseUrl no está configurado. " +
                "Debe venir de Key Vault: Affinity--BaseUrl");
        }

        var baseUrlNormalizada = _opciones.BaseUrl.TrimEnd();
        if (baseUrlNormalizada.Length > 0 && !baseUrlNormalizada.EndsWith('/'))
        {
            baseUrlNormalizada += '/';
        }
        _httpClient.BaseAddress = new Uri(baseUrlNormalizada, UriKind.Absolute);
    }

    /// <summary>
    /// Autentica con Affinity API y obtiene token JWT
    /// </summary>
    public async Task<string> AutenticarAsync(CancellationToken cancellationToken = default)
    {
        var credenciales = new
        {
            username = _opciones.Username,
            password = _opciones.Password
        };

        var content = new StringContent(
            JsonSerializer.Serialize(credenciales),
            Encoding.UTF8,
            "application/json");

        // BaseAddress termina en /; path sin barra inicial para evitar 7007//user/authenticate (404)
        var path = AffinityEndpoints.Authenticate.TrimStart('/');
        var url = $"{_httpClient.BaseAddress}{path}";
        var respuesta = await _httpClient.PostAsync(url, content, cancellationToken);
        
        var contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
        {
            var mensajeError = $"Error al autenticar en Affinity. Status: {respuesta.StatusCode}";
            if (!string.IsNullOrEmpty(contenidoRespuesta))
            {
                mensajeError += $". Respuesta del API: {contenidoRespuesta}";
            }
            if ((int)respuesta.StatusCode == 400 && string.IsNullOrEmpty(_opciones.Username))
            {
                mensajeError += " (Comprueba Affinity:Username y Affinity:Password en configuración o user-secrets.)";
            }
            throw new InvalidOperationException(mensajeError);
        }

        // Affinity devuelve: {"token":"...", "expiration":3600}
        var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(contenidoRespuesta, _jsonOptions);

        if (string.IsNullOrWhiteSpace(tokenResponse?.Token))
        {
            throw new InvalidOperationException(
                $"No se pudo obtener el token de autenticación. Respuesta recibida: {contenidoRespuesta}");
        }

        _token = tokenResponse.Token;
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _token);

        return _token;
    }

    /// <summary>
    /// Realiza una petición GET a un endpoint de Affinity
    /// </summary>
    public async Task<string> GetAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        var fullUrl = $"{_httpClient.BaseAddress}{endpoint.TrimStart('/')}";

        // Asegurar autenticación
        if (_token == null)
        {
            await AutenticarAsync(cancellationToken);
        }

        var respuesta = await _httpClient.GetAsync(fullUrl, cancellationToken);

        // Si falla por autenticación, reintentar
        if (respuesta.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            await AutenticarAsync(cancellationToken);
            respuesta = await _httpClient.GetAsync(fullUrl, cancellationToken);
        }

        respuesta.EnsureSuccessStatusCode();

        var contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        // Deserializar para extraer el campo Data si existe
        var resultado = JsonSerializer.Deserialize<AffinityRespuestaDinamica>(contenidoRespuesta, _jsonOptions);

        if (resultado?.Status == true && 
            resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Undefined && 
            resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            return resultado.Data.GetRawText();
        }

        // Si no hay Data, retornar respuesta completa o array vacío
        return string.IsNullOrWhiteSpace(contenidoRespuesta) ? "[]" : contenidoRespuesta;
    }

    /// <summary>
    /// Realiza una petición POST a un endpoint de Affinity
    /// </summary>
    public async Task<(bool Exitoso, string? JsonRespuesta, string? MensajeError)> PostAsync(
        string endpoint,
        string jsonBody,
        CancellationToken cancellationToken = default)
    {
        var fullUrl = $"{_httpClient.BaseAddress}{endpoint.TrimStart('/')}";

        // Asegurar autenticación
        if (_token == null)
        {
            await AutenticarAsync(cancellationToken);
        }

        var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        var respuesta = await _httpClient.PostAsync(fullUrl, content, cancellationToken);

        // Si falla por autenticación, reintentar
        if (respuesta.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            await AutenticarAsync(cancellationToken);
            respuesta = await _httpClient.PostAsync(fullUrl, content, cancellationToken);
        }

        var contenidoRespuesta = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
        {
            var mensajeError = $"Error HTTP {(int)respuesta.StatusCode}: {respuesta.StatusCode}";
            return (false, contenidoRespuesta, mensajeError);
        }

        // Deserializar para verificar status de Affinity
        if (string.IsNullOrWhiteSpace(contenidoRespuesta))
        {
            return (false, null, "La respuesta de Affinity está vacía o es null");
        }

        var resultado = JsonSerializer.Deserialize<AffinityRespuestaDinamica>(contenidoRespuesta, _jsonOptions);

        if (resultado?.Status != true)
        {
            var errorMessage = resultado?.Message ?? "Error desconocido de Affinity";
            return (false, contenidoRespuesta, errorMessage);
        }

        // Retornar el JSON del Data
        var jsonData = resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Undefined
            && resultado.Data.ValueKind != System.Text.Json.JsonValueKind.Null
            ? resultado.Data.GetRawText()
            : contenidoRespuesta;

        return (true, jsonData, null);
    }

    /// <summary>
    /// DTO para deserialización de token de autenticación de Affinity
    /// </summary>
    private sealed class TokenResponse
    {
        /// <summary>
        /// Token JWT de autenticación
        /// </summary>
        public string? Token { get; }

        /// <summary>
        /// Constructor para deserialización JSON
        /// </summary>
        /// <param name="token">Token JWT de autenticación</param>
        [JsonConstructor]
        public TokenResponse(string? token)
        {
            Token = token;
        }
    }

    /// <summary>
    /// DTO para deserialización de respuesta dinámica de Affinity
    /// </summary>
    private sealed class AffinityRespuestaDinamica
    {
        /// <summary>
        /// Indica si la operación fue exitosa
        /// </summary>
        public bool Status { get; }

        /// <summary>
        /// Mensaje de respuesta o error
        /// </summary>
        public string? Message { get; }

        /// <summary>
        /// Datos de la respuesta en formato JSON
        /// </summary>
        public JsonElement Data { get; }

        /// <summary>
        /// Constructor para deserialización JSON
        /// </summary>
        /// <param name="status">Indica si la operación fue exitosa</param>
        /// <param name="message">Mensaje de respuesta o error</param>
        /// <param name="data">Datos de la respuesta en formato JSON</param>
        [JsonConstructor]
        public AffinityRespuestaDinamica(bool status, string? message, JsonElement data)
        {
            Status = status;
            Message = message;
            Data = data;
        }
    }
}
