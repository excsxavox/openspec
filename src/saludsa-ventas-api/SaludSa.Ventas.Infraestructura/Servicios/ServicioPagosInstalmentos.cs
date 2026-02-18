using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dtos;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioPagosInstalmentos para consultar pagos e instalmentos desde Affinity API
/// </summary>
public class ServicioPagosInstalmentos : IServicioPagosInstalmentos
{
    private const string ClaveLogIdContrato = "IdContrato";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogStatusCode = "StatusCode";
    private const string ClaveLogStatus = "Status";
    
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<AffinityClienteOptions> _opcionesAffinity;
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ILoggerPort _loggerEventGrid;
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
        // No usar PropertyNamingPolicy porque la API usa nombres mixtos (Total_paid, total_credit_note, etc.)
    };

    /// <summary>
    /// Inicializa una nueva instancia del servicio de pagos e instalmentos
    /// </summary>
    public ServicioPagosInstalmentos(
        IHttpClientFactory httpClientFactory,
        IOptions<AffinityClienteOptions> opcionesAffinity,
        IAffinityClientePort affinityCliente,
        ILoggerPort loggerEventGrid)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _opcionesAffinity = opcionesAffinity ?? throw new ArgumentNullException(nameof(opcionesAffinity));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los pagos e instalmentos de un contrato desde Affinity API
    /// </summary>
    public async Task<PagosInstalmentosExternoDto?> ObtenerPagosInstalmentosAsync(
        string idContrato,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idContrato))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar pagos con ID de contrato vacío",
                new Dictionary<string, string>
                {
                    { ClaveLogIdContrato, "null o vacío" }
                });
            return null;
        }

        try
        {
            // Obtener el token de Affinity antes de hacer la petición
            string token;
            try
            {
                token = await _affinityCliente.AutenticarAsync(cancellationToken);
            }
            catch (Exception authEx)
            {
                _loggerEventGrid.Error(
                    "Error al autenticar con Affinity para obtener pagos",
                    authEx,
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdContrato, idContrato },
                        { ClaveLogMensaje, authEx.Message }
                    });
                return null;
            }
            
            var httpClient = CrearHttpClient();
            var url = $"/api/sales/PaymentInstallments/{idContrato}";
            
            // Agregar el token Bearer al header de autorización
            httpClient.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", token);
            
            var response = await httpClient.GetAsync(url, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                // Si es 404, no hay pagos (no es un error crítico)
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    _loggerEventGrid.Info(
                        "No se encontraron pagos para el contrato",
                        new Dictionary<string, string>
                        {
                            { ClaveLogIdContrato, idContrato }
                        });
                    return null;
                }

                // Para otros errores HTTP, loguear y retornar null
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _loggerEventGrid.Warning(
                    "Error al consultar pagos desde Affinity",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdContrato, idContrato },
                        { ClaveLogStatusCode, ((int)response.StatusCode).ToString() },
                        { ClaveLogMensaje, errorContent }
                    });
                return null;
            }

            // Deserializar la respuesta con el wrapper
            var respuestaWrapper = await response.Content.ReadFromJsonAsync<PagosInstalmentosApiResponse>(
                JsonOptions,
                cancellationToken);

            // Validar que la respuesta sea exitosa
            if (respuestaWrapper == null)
            {
                _loggerEventGrid.Warning(
                    "Respuesta nula al consultar pagos desde Affinity",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdContrato, idContrato }
                    });
                return null;
            }

            // Si status es false, loguear el error y retornar null
            if (!respuestaWrapper.Status)
            {
                var errorMessage = respuestaWrapper.Error?.Message ?? respuestaWrapper.Message ?? "Error desconocido";
                _loggerEventGrid.Warning(
                    "Affinity retornó status false al consultar pagos",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdContrato, idContrato },
                        { ClaveLogStatus, respuestaWrapper.Status.ToString() },
                        { ClaveLogMensaje, errorMessage }
                    });
                return null;
            }

            // Retornar los datos del campo data
            return respuestaWrapper.Data;
        }
        catch (HttpRequestException ex)
        {
            _loggerEventGrid.Error(
                "Error de red al consultar pagos desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdContrato, idContrato },
                    { ClaveLogMensaje, ex.Message }
                });
            return null;
        }
        catch (TaskCanceledException ex)
        {
            _loggerEventGrid.Warning(
                "Timeout al consultar pagos desde Affinity",
                new Dictionary<string, string>
                {
                    { ClaveLogIdContrato, idContrato },
                    { ClaveLogMensaje, ex.Message }
                });
            return null;
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta de pagos desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdContrato, idContrato },
                    { ClaveLogMensaje, ex.Message }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar pagos desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdContrato, idContrato },
                    { ClaveLogMensaje, ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Crea y configura un HttpClient para consultar la API de pagos de Affinity
    /// </summary>
    private HttpClient CrearHttpClient()
    {
        // Obtener la BaseUrl de Affinity desde las opciones configuradas (que vienen de Key Vault)
        var baseUrl = _opcionesAffinity.Value.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "AffinityClienteOptions.BaseUrl no está configurado. " +
                "Debe venir de Key Vault: Affinity--BaseUrl");
        }

        var httpClient = _httpClientFactory.CreateClient();
        
        // Normalizar la URL base asegurando que termine con '/'
        var normalizedUrl = baseUrl.TrimEnd();
        if (!normalizedUrl.EndsWith('/'))
        {
            normalizedUrl += '/';
        }
        
        httpClient.BaseAddress = new Uri(normalizedUrl, UriKind.Absolute);
        httpClient.Timeout = TimeSpan.FromSeconds(30);
        httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
        
        return httpClient;
    }
}

/// <summary>
/// DTO que representa la respuesta completa de la API de pagos e instalmentos
/// </summary>
internal record PagosInstalmentosApiResponse
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    public bool Status { get; init; }

    /// <summary>
    /// Datos de pagos e instalmentos
    /// </summary>
    public PagosInstalmentosExternoDto? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorInfoDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}
