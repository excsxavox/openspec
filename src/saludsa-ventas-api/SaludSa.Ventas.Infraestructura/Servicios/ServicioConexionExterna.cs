using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioConexionExterna para ejecutar llamadas HTTP a endpoints externos
/// mediante la API de conexión externa
/// </summary>
public class ServicioConexionExterna : IServicioConexionExterna
{
    private const string CLAVE_LOG_URL = "Url";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";
    private const string CLAVE_LOG_STATUS_CODE = "StatusCode";
    private const string CLAVE_LOG_METODO = "Metodo";
    private const string CONTENT_TYPE_JSON = "application/json";
    
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _loggerEventGrid;
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Inicializa una nueva instancia del servicio de conexión externa
    /// </summary>
    public ServicioConexionExterna(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILoggerPort loggerEventGrid)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta una llamada HTTP GET a un endpoint externo mediante la API de conexión externa
    /// </summary>
    public async Task<LlamadaExternaRespuesta> EjecutarGetAsync(
        string url,
        Dictionary<string, string>? encabezados = null,
        int timeoutSegundos = 30,
        CancellationToken cancellationToken = default)
    {
        return await EjecutarLlamadaAsync(
            url,
            "GET",
            null,
            null,
            encabezados,
            timeoutSegundos,
            cancellationToken);
    }

    /// <summary>
    /// Ejecuta una llamada HTTP POST a un endpoint externo mediante la API de conexión externa
    /// </summary>
    public async Task<LlamadaExternaRespuesta> EjecutarPostAsync(
        string url,
        string? cuerpo = null,
        string? contentType = null,
        Dictionary<string, string>? encabezados = null,
        int timeoutSegundos = 30,
        CancellationToken cancellationToken = default)
    {
        return await EjecutarLlamadaAsync(
            url,
            "POST",
            cuerpo,
            contentType,
            encabezados,
            timeoutSegundos,
            cancellationToken);
    }

    /// <summary>
    /// Ejecuta una llamada HTTP mediante la API de conexión externa
    /// </summary>
    private async Task<LlamadaExternaRespuesta> EjecutarLlamadaAsync(
        string url,
        string metodo,
        string? cuerpo,
        string? contentType,
        Dictionary<string, string>? encabezados,
        int timeoutSegundos,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new ArgumentException("La URL no puede ser nula o vacía", nameof(url));
        }

        try
        {
            var httpClient = CrearHttpClient();
            var conexionExternaBaseUrl = ObtenerBaseUrlConexionExterna();
            var endpointConexionExterna = $"{conexionExternaBaseUrl}/api/conexion-externa/v1/llamar";

            // Construir el request para la API de conexión externa
            var request = new
            {
                url = url,
                metodo = metodo,
                cuerpo = cuerpo,
                contentType = contentType ?? (cuerpo != null ? CONTENT_TYPE_JSON : null),
                encabezados = encabezados,
                timeoutSegundos = timeoutSegundos
            };

            var jsonRequest = JsonSerializer.Serialize(request, JsonOptions);
            var content = new StringContent(jsonRequest, Encoding.UTF8, CONTENT_TYPE_JSON);

            var response = await httpClient.PostAsync(endpointConexionExterna, content, cancellationToken);

            // Leer el contenido de la respuesta (la API de conexión externa retorna el contenido del endpoint externo)
            var contenidoBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            var contenidoString = Encoding.UTF8.GetString(contenidoBytes);

            // La API de conexión externa establece Response.StatusCode = respuesta.CodigoEstado
            // Esto significa que el StatusCode de la respuesta HTTP es el código de estado del endpoint externo
            // Si la API de conexión externa tiene un error propio (400, 502, 504), esos códigos indican errores de la API
            // Si el StatusCode es 200, significa que el endpoint externo respondió exitosamente
            var codigoEstadoExterno = (int)response.StatusCode;

            // Si la API de conexión externa retorna errores propios (400, 502, 504), son errores de la API, no del endpoint externo
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest ||
                response.StatusCode == System.Net.HttpStatusCode.BadGateway ||
                response.StatusCode == System.Net.HttpStatusCode.GatewayTimeout)
            {
                _loggerEventGrid.Warning(
                    "Error al ejecutar llamada externa mediante API de conexión externa",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_URL, url },
                        { CLAVE_LOG_METODO, metodo },
                        { CLAVE_LOG_STATUS_CODE, codigoEstadoExterno.ToString() },
                        { CLAVE_LOG_MENSAJE, contenidoString }
                    });
            }

            return new LlamadaExternaRespuesta
            {
                CodigoEstado = codigoEstadoExterno,
                Contenido = contenidoString,
                TipoContenido = response.Content.Headers.ContentType?.MediaType ?? CONTENT_TYPE_JSON,
                Encabezados = response.Headers
                    .Where(h => !EsEncabezadoHopByHop(h.Key))
                    .ToDictionary(
                        h => h.Key,
                        h => string.Join(", ", h.Value),
                        StringComparer.OrdinalIgnoreCase)
            };
        }
        catch (HttpRequestException ex)
        {
            _loggerEventGrid.Error(
                "Error de red al ejecutar llamada externa mediante API de conexión externa",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_URL, url },
                    { CLAVE_LOG_METODO, metodo },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            throw;
        }
        catch (TaskCanceledException ex)
        {
            _loggerEventGrid.Warning(
                "Timeout al ejecutar llamada externa mediante API de conexión externa",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_URL, url },
                    { CLAVE_LOG_METODO, metodo },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al ejecutar llamada externa mediante API de conexión externa",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_URL, url },
                    { CLAVE_LOG_METODO, metodo },
                    { CLAVE_LOG_MENSAJE, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Crea y configura un HttpClient para consultar la API de conexión externa
    /// </summary>
    private HttpClient CrearHttpClient()
    {
        var httpClient = _httpClientFactory.CreateClient("ConexionExternaApi");
        httpClient.Timeout = TimeSpan.FromSeconds(60);
        httpClient.DefaultRequestHeaders.Add("Accept", CONTENT_TYPE_JSON);
        return httpClient;
    }

    /// <summary>
    /// Obtiene la URL base de la API de conexión externa desde la configuración
    /// </summary>
    private string ObtenerBaseUrlConexionExterna()
    {
        var baseUrl = _configuration["ConexionExternaApi:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "La configuración 'ConexionExternaApi:BaseUrl' no está definida. " +
                "Debe venir de Key Vault: ConexionExternaApi--BaseUrl o configurarse en appsettings.json");
        }

        // Normalizar la URL base asegurando que termine con '/'
        var normalizedUrl = baseUrl.TrimEnd();
        if (!normalizedUrl.EndsWith('/'))
        {
            normalizedUrl += '/';
        }

        return normalizedUrl;
    }

    /// <summary>
    /// Verifica si un encabezado es hop-by-hop y no debe reenviarse
    /// </summary>
    private static bool EsEncabezadoHopByHop(string nombre)
    {
        var excluidos = new[] { "Connection", "Transfer-Encoding", "Keep-Alive", "Upgrade" };
        return excluidos.Contains(nombre, StringComparer.OrdinalIgnoreCase);
    }
}
