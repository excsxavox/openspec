using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.NotifyExportJobFunction.Domain.Entities;
using SaludSa.NotifyExportJobFunction.Domain.Ports;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.NotifyExportJobFunction.Infrastructure.Adapter;

/// <summary>
/// Adaptador HTTP para comunicarse con el Realtime Gateway.
/// Obtiene la URL base desde Azure Key Vault usando IServicioKeyVault, con fallback a configuración directa.
/// Soporta múltiples tipos de jobs (Export, BulkLoad) con endpoints diferentes.
/// </summary>
public class RealtimeGatewayAdapter : IRealtimeGatewayPort
{
    private readonly HttpClient _httpClient;
    private readonly IServicioKeyVault? _keyVault;
    private readonly IConfiguration? _configuration;
    private readonly string? _secretName;
    private readonly string? _directUrl;
    private readonly ILogger<RealtimeGatewayAdapter> _logger;
    private string? _cachedUrl;

    /// <summary>
    /// Crea una instancia del adaptador usando IServicioKeyVault para obtener la URL base.
    /// </summary>
    /// <param name="httpClient">Cliente HTTP para realizar las peticiones</param>
    /// <param name="keyVault">Servicio de Key Vault para obtener secrets (opcional)</param>
    /// <param name="secretName">Nombre del secret que contiene la URL base del Realtime Gateway (opcional si se usa directUrl)</param>
    /// <param name="logger">Logger opcional</param>
    /// <param name="configuration">Configuración para obtener URL directa como fallback (opcional)</param>
    /// <param name="directUrl">URL directa del Realtime Gateway como fallback (opcional)</param>
    public RealtimeGatewayAdapter(
        HttpClient httpClient,
        IServicioKeyVault? keyVault,
        string? secretName,
        ILogger<RealtimeGatewayAdapter> logger,
        IConfiguration? configuration = null,
        string? directUrl = null)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _keyVault = keyVault;
        _secretName = secretName;
        _configuration = configuration;
        _directUrl = directUrl;

        // Validar que al menos una fuente de URL esté configurada
        if (string.IsNullOrWhiteSpace(secretName) && string.IsNullOrWhiteSpace(directUrl) && 
            (configuration == null || string.IsNullOrWhiteSpace(configuration["RealtimeGateway:Url"])))
        {
            throw new InvalidOperationException(
                "Debe configurar RealtimeGatewaySecretName en Key Vault");
        }
    }

    /// <summary>
    /// Obtiene la URL del Realtime Gateway desde Key Vault, configuración directa o fallback.
    /// </summary>
    private async Task<string> ObtenerUrlAsync()
    {
        // Usar caché si ya se obtuvo
        if (!string.IsNullOrEmpty(_cachedUrl))
        {
            return _cachedUrl;
        }

        // Intentar obtener desde Key Vault primero
        if (_keyVault != null && !string.IsNullOrWhiteSpace(_secretName))
        {
            try
            {
                var url = await _keyVault.ObtenerSecretoONuloAsync(_secretName);
                if (!string.IsNullOrWhiteSpace(url))
                {
                    _cachedUrl = url;
                    var secretNameLog = _secretName;
                    if (_logger.IsEnabled(LogLevel.Information))
                    {
                        _logger.LogInformation("[RealtimeGateway] URL obtenida desde Key Vault secret: {SecretName}", secretNameLog);
                    }
                    return _cachedUrl;
                }
            }
            catch (Exception ex)
            {
                var secretNameWarning = _secretName;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(ex, "[RealtimeGateway] No se pudo obtener secret '{SecretName}' desde Key Vault, intentando fallback", secretNameWarning);
                }
            }
        }

        // Fallback: URL directa pasada al constructor
        if (!string.IsNullOrWhiteSpace(_directUrl))
        {
            _cachedUrl = _directUrl;
            _logger.LogInformation("[RealtimeGateway] URL obtenida desde configuración directa (directUrl)");
            return _cachedUrl;
        }

        // Fallback: URL desde configuración
        if (_configuration != null)
        {
            var url = _configuration["RealtimeGateway:Url"];
            if (!string.IsNullOrWhiteSpace(url))
            {
                _cachedUrl = url;
                _logger.LogInformation("[RealtimeGateway] URL obtenida desde configuración (RealtimeGateway:Url)");
                return _cachedUrl;
            }
        }

        throw new InvalidOperationException("No se pudo obtener la URL del Realtime Gateway");
    }

    /// <summary>
    /// Determina el endpoint según el tipo de job
    /// </summary>
    private string ObtenerEndpoint(ExportJobEvent evento)
    {
        // Si JobType es "BulkLoad" o ApiSource es "Usuarios", usar endpoint de carga masiva
        if (evento.JobType?.Equals("BulkLoad", StringComparison.OrdinalIgnoreCase) == true ||
            evento.ApiSource?.Equals("Usuarios", StringComparison.OrdinalIgnoreCase) == true)
        {
            return "/internal/realtime/bulk-load/notify";
        }

        // Por defecto, usar endpoint de exportaciones (compatibilidad hacia atrás)
        return "/internal/realtime/exports/notify";
    }

    public async Task NotificarAsync(ExportJobEvent evento, CancellationToken cancellationToken = default)
    {
        try
        {
            var baseUrl = await ObtenerUrlAsync();
            var endpoint = ObtenerEndpoint(evento);
            var url = $"{baseUrl.TrimEnd('/')}{endpoint}";

            _logger.LogDebug("Enviando notificación a: {Url}, JobType={JobType}, ApiSource={ApiSource}", 
                url, evento.JobType ?? "N/A", evento.ApiSource ?? "N/A");

            var response = await _httpClient.PostAsJsonAsync(url, evento, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException(
                    $"Error al notificar al Realtime Gateway. Status: {response.StatusCode}, Response: {errorContent}");
            }

            _logger.LogDebug("Notificación enviada al Realtime Gateway: JobId={JobId}, Endpoint={Endpoint}", 
                evento.JobId, endpoint);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar notificación al Realtime Gateway: JobId={JobId}, JobType={JobType}", 
                evento.JobId, evento.JobType ?? "N/A");
            throw;
        }
    }
}