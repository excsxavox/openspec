using System.Net.Http.Json;
using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dtos;
using Microsoft.Extensions.Configuration;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioDependientes para consultar dependientes desde una API externa
/// </summary>
public class ServicioDependientes : IServicioDependientes
{
    private const string ClaveLogNumeroCertificado = "NumeroCertificado";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogStatusCode = "StatusCode";
    private const string ClaveLogStatus = "Status";
    
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _loggerEventGrid;
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ServicioDependientes(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILoggerPort loggerEventGrid)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los dependientes de un contrato desde la API externa
    /// </summary>
    public async Task<List<DependienteExternoDto>> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroCertificado))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar dependientes con número de certificado vacío",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroCertificado, "null o vacío" }
                });
            return new List<DependienteExternoDto>();
        }

        try
        {
            var httpClient = CrearHttpClient();
            var url = $"/api/dependents/{numeroCertificado}";
            
            var response = await httpClient.GetAsync(url, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                // Si es 404, no hay dependientes (no es un error crítico)
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    _loggerEventGrid.Info(
                        "No se encontraron dependientes para el certificado",
                        new Dictionary<string, string>
                        {
                            { ClaveLogNumeroCertificado, numeroCertificado }
                        });
                    return new List<DependienteExternoDto>();
                }

                // Para otros errores HTTP, loguear y retornar lista vacía
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _loggerEventGrid.Warning(
                    "Error al consultar dependientes desde API externa",
                    new Dictionary<string, string>
                    {
                        { ClaveLogNumeroCertificado, numeroCertificado },
                        { ClaveLogStatusCode, ((int)response.StatusCode).ToString() },
                        { ClaveLogMensaje, errorContent }
                    });
                return new List<DependienteExternoDto>();
            }

            // Deserializar la respuesta con el wrapper
            var respuestaWrapper = await response.Content.ReadFromJsonAsync<DependientesApiResponse>(
                JsonOptions,
                cancellationToken);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null)
            {
                _loggerEventGrid.Warning(
                    "Respuesta nula al consultar dependientes desde API externa",
                    new Dictionary<string, string>
                    {
                        { ClaveLogNumeroCertificado, numeroCertificado }
                    });
                return new List<DependienteExternoDto>();
            }

            // Si status es false, loguear el error y retornar lista vacía
            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _loggerEventGrid.Warning(
                    "La API de dependientes retornó status false",
                    new Dictionary<string, string>
                    {
                        { ClaveLogNumeroCertificado, numeroCertificado },
                        { ClaveLogStatus, respuestaWrapper.Status.ToString() },
                        { ClaveLogMensaje, errorMessage }
                    });
                return new List<DependienteExternoDto>();
            }

            // Retornar los dependientes del campo data
            return respuestaWrapper.Data ?? new List<DependienteExternoDto>();
        }
        catch (HttpRequestException ex)
        {
            _loggerEventGrid.Error(
                "Error de red al consultar dependientes desde API externa",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroCertificado, numeroCertificado },
                    { ClaveLogMensaje, ex.Message }
                });
            return new List<DependienteExternoDto>();
        }
        catch (TaskCanceledException ex)
        {
            _loggerEventGrid.Warning(
                "Timeout al consultar dependientes desde API externa",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroCertificado, numeroCertificado },
                    { ClaveLogMensaje, ex.Message }
                });
            return new List<DependienteExternoDto>();
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta de dependientes desde API externa",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroCertificado, numeroCertificado },
                    { ClaveLogMensaje, ex.Message }
                });
            return new List<DependienteExternoDto>();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar dependientes desde API externa",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroCertificado, numeroCertificado },
                    { ClaveLogMensaje, ex.Message }
                });
            return new List<DependienteExternoDto>();
        }
    }

    /// <summary>
    /// Crea y configura un HttpClient para consultar la API de dependientes
    /// </summary>
    private HttpClient CrearHttpClient()
    {
        // Intentar usar el HttpClient con nombre "DependientesApi" si está configurado
        try
        {
            var httpClient = _httpClientFactory.CreateClient("DependientesApi");
            return httpClient;
        }
        catch (InvalidOperationException)
        {
            // Si no existe el cliente con nombre, crear uno genérico como fallback
            var baseUrl = _configuration["DependientesApi:BaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException(
                    "La configuración 'DependientesApi:BaseUrl' no está definida en appsettings.json");
            }

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.BaseAddress = new Uri(baseUrl);
            httpClient.Timeout = TimeSpan.FromSeconds(30);
            return httpClient;
        }
    }
}

/// <summary>
/// DTO que representa la respuesta completa de la API de dependientes
/// </summary>
internal record DependientesApiResponse
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    public bool Status { get; init; }

    /// <summary>
    /// Lista de dependientes
    /// </summary>
    public List<DependienteExternoDto>? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorInfoDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}
