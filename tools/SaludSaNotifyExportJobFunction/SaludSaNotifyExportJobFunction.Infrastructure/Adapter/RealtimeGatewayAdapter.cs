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
/// Soporta múltiples tipos de jobs (Export, BulkLoad) con URLs diferentes según el tipo.
/// </summary>
public class RealtimeGatewayAdapter : IRealtimeGatewayPort
{
    private readonly HttpClient _httpClient;
    private readonly IServicioKeyVault? _keyVault;
    private readonly IConfiguration? _configuration;
    private readonly string? _secretNameUsuarios;
    private readonly string? _secretNameReportes;
    private readonly string? _directUrlUsuarios;
    private readonly string? _directUrlReportes;
    private readonly ILogger<RealtimeGatewayAdapter> _logger;
    private string? _cachedUrlUsuarios;
    private string? _cachedUrlReportes;

    /// <summary>
    /// Crea una instancia del adaptador usando IServicioKeyVault para obtener la URL base.
    /// </summary>
    public RealtimeGatewayAdapter(
        HttpClient httpClient,
        IServicioKeyVault? keyVault,
        string? secretNameUsuarios,
        string? secretNameReportes,
        ILogger<RealtimeGatewayAdapter> logger,
        IConfiguration? configuration = null,
        string? directUrlUsuarios = null,
        string? directUrlReportes = null)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _keyVault = keyVault;
        _secretNameUsuarios = secretNameUsuarios;
        _secretNameReportes = secretNameReportes;
        _configuration = configuration;
        _directUrlUsuarios = directUrlUsuarios;
        _directUrlReportes = directUrlReportes;
    }

    /// <summary>
    /// Obtiene la URL del Realtime Gateway según el tipo de job
    /// </summary>
    private async Task<string> ObtenerUrlAsync(ExportJobEvent evento)
    {
        // Determinar si es job de usuarios o reportes
        bool esUsuarios = evento.JobType?.Equals("BulkLoad", StringComparison.OrdinalIgnoreCase) == true ||
                          evento.ApiSource?.Equals("Usuarios", StringComparison.OrdinalIgnoreCase) == true;

        if (esUsuarios)
        {
            // Usar caché si ya se obtuvo
            if (!string.IsNullOrEmpty(_cachedUrlUsuarios))
            {
                return _cachedUrlUsuarios;
            }

            // Intentar obtener desde Key Vault primero
            if (_keyVault != null && !string.IsNullOrWhiteSpace(_secretNameUsuarios))
            {
                try
                {
                    var url = await _keyVault.ObtenerSecretoONuloAsync(_secretNameUsuarios);
                    if (!string.IsNullOrWhiteSpace(url))
                    {
                        _cachedUrlUsuarios = url;
                        _logger.LogInformation("[RealtimeGateway] URL Usuarios obtenida desde Key Vault: {SecretName}", _secretNameUsuarios);
                        return _cachedUrlUsuarios;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "[RealtimeGateway] No se pudo obtener secret '{SecretName}' desde Key Vault, intentando fallback", _secretNameUsuarios);
                }
            }

            // Fallback: URL directa
            if (!string.IsNullOrWhiteSpace(_directUrlUsuarios))
            {
                _cachedUrlUsuarios = _directUrlUsuarios;
                _logger.LogInformation("[RealtimeGateway] URL Usuarios obtenida desde configuración directa");
                return _cachedUrlUsuarios;
            }

            // Fallback: URL desde configuración
            if (_configuration != null)
            {
                var url = _configuration["RealtimeGateway:UrlUsuarios"];
                if (!string.IsNullOrWhiteSpace(url))
                {
                    _cachedUrlUsuarios = url;
                    _logger.LogInformation("[RealtimeGateway] URL Usuarios obtenida desde configuración");
                    return _cachedUrlUsuarios;
                }
            }
        }
        else
        {
            // Job de Reportes/Export
            // Usar caché si ya se obtuvo
            if (!string.IsNullOrEmpty(_cachedUrlReportes))
            {
                return _cachedUrlReportes;
            }

            // Intentar obtener desde Key Vault primero
            if (_keyVault != null && !string.IsNullOrWhiteSpace(_secretNameReportes))
            {
                try
                {
                    var url = await _keyVault.ObtenerSecretoONuloAsync(_secretNameReportes);
                    if (!string.IsNullOrWhiteSpace(url))
                    {
                        _cachedUrlReportes = url;
                        _logger.LogInformation("[RealtimeGateway] URL Reportes obtenida desde Key Vault: {SecretName}", _secretNameReportes);
                        return _cachedUrlReportes;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "[RealtimeGateway] No se pudo obtener secret '{SecretName}' desde Key Vault, intentando fallback", _secretNameReportes);
                }
            }

            // Fallback: URL directa
            if (!string.IsNullOrWhiteSpace(_directUrlReportes))
            {
                _cachedUrlReportes = _directUrlReportes;
                _logger.LogInformation("[RealtimeGateway] URL Reportes obtenida desde configuración directa");
                return _cachedUrlReportes;
            }

            // Fallback: URL desde configuración (compatibilidad hacia atrás)
            if (_configuration != null)
            {
                var url = _configuration["RealtimeGateway:UrlReportes"] 
                       ?? _configuration["RealtimeGateway:Url"]; // Fallback al antiguo
                if (!string.IsNullOrWhiteSpace(url))
                {
                    _cachedUrlReportes = url;
                    _logger.LogInformation("[RealtimeGateway] URL Reportes obtenida desde configuración");
                    return _cachedUrlReportes;
                }
            }
        }

        throw new InvalidOperationException($"No se pudo obtener la URL del Realtime Gateway para {(esUsuarios ? "Usuarios" : "Reportes")}");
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

        // Por defecto, usar endpoint de exportaciones
        return "/internal/realtime/exports/notify";
    }

    public async Task NotificarAsync(ExportJobEvent evento, CancellationToken cancellationToken = default)
    {
        try
        {
            var baseUrl = await ObtenerUrlAsync(evento);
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