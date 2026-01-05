using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.NotifyExportJobFunction.Domain.Entities;
using SaludSa.NotifyExportJobFunction.Domain.Ports;

namespace SaludSa.NotifyExportJobFunction.Infrastructure.Adapter;

/// <summary>
/// Adaptador HTTP para comunicarse con el Realtime Gateway
/// </summary>
public class RealtimeGatewayAdapter : IRealtimeGatewayPort
{
    private readonly HttpClient _httpClient;
    private readonly string _realtimeGatewayUrl;
    private readonly ILogger<RealtimeGatewayAdapter> _logger;

    public RealtimeGatewayAdapter(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<RealtimeGatewayAdapter> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _realtimeGatewayUrl = configuration["RealtimeGateway:BaseUrl"]
            ?? throw new InvalidOperationException("RealtimeGateway:BaseUrl no está configurado");
    }

    public async Task NotificarAsync(ExportJobEvent evento, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"{_realtimeGatewayUrl.TrimEnd('/')}/internal/realtime/exports/notify";
            
            var response = await _httpClient.PostAsJsonAsync(url, evento, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException(
                    $"Error al notificar al Realtime Gateway. Status: {response.StatusCode}, Response: {errorContent}");
            }

            _logger.LogDebug("Notificación enviada al Realtime Gateway: JobId={JobId}", evento.JobId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar notificación al Realtime Gateway: JobId={JobId}", evento.JobId);
            throw;
        }
    }
}