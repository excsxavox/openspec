using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SaludSa.NotifyExportJobFunction.Application.UseCases;
using SaludSa.NotifyExportJobFunction.Domain.Entities;

namespace SaludSa.NotifyExportJobFunction.Function;

/// <summary>
/// Azure Function que consume eventos del Service Bus Topic y notifica al Realtime Gateway
/// </summary>
public class FnNotifyExportJob
{
    private readonly ILogger<FnNotifyExportJob> _logger;
    private readonly NotificarExportJobUseCase _notificarUseCase;

    public FnNotifyExportJob(
        ILogger<FnNotifyExportJob> logger,
        NotificarExportJobUseCase notificarUseCase)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _notificarUseCase = notificarUseCase ?? throw new ArgumentNullException(nameof(notificarUseCase));
    }

    /// <summary>
    /// Function para procesar eventos de exportación de reportes
    /// Subscription: signalr-notify-sub (original, sin filtros específicos para compatibilidad)
    /// </summary>
    [Function("NotifyExportJob")]
    public async Task Run(
        [ServiceBusTrigger("export-events-topic", "signalr-notify-sub", Connection = "ServiceBusConnection")] 
        ServiceBusReceivedMessage message,
        FunctionContext context)
    {
        try
        {
            if (message.Body == null)
            {
                return;
            }

            var messageBody = message.Body.ToString();
            if (string.IsNullOrWhiteSpace(messageBody))
            {
                return;
            }

            // Filtrar por ApiSource si está presente en las propiedades del mensaje
            var apiSource = message.ApplicationProperties.ContainsKey("ApiSource") 
                ? message.ApplicationProperties["ApiSource"]?.ToString() 
                : null;

            // Si ApiSource está presente y no es "Reportes", ignorar el mensaje
            if (!string.IsNullOrWhiteSpace(apiSource) && 
                !apiSource.Equals("Reportes", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Mensaje ignorado: ApiSource={ApiSource} no corresponde a Reportes", apiSource);
                return;
            }

            var evento = JsonSerializer.Deserialize<ExportJobEvent>(
                messageBody,
                new JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true 
                });

            if (evento == null)
            {
                return;
            }

            // Establecer ApiSource si no está presente (compatibilidad hacia atrás)
            if (string.IsNullOrWhiteSpace(evento.ApiSource))
            {
                evento.ApiSource = "Reportes";
            }

            // Establecer JobType si no está presente (compatibilidad hacia atrás)
            if (string.IsNullOrWhiteSpace(evento.JobType))
            {
                evento.JobType = "Export";
            }

            await _notificarUseCase.HandleAsync(evento, context.CancellationToken);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error de deserialización JSON. MessageId: {MessageId}", message.MessageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar evento. MessageId: {MessageId}", message.MessageId);
            throw;
        }
    }

    /// <summary>
    /// Function para procesar eventos de carga masiva de usuarios
    /// Subscription: signalr-notify-sub-usuarios (con filtro ApiSource = 'Usuarios' o Subject LIKE 'BulkLoadJob.%')
    /// </summary>
    [Function("NotifyBulkLoadJob")]
    public async Task RunBulkLoad(
        [ServiceBusTrigger("export-events-topic", "signalr-notify-sub-usuarios", Connection = "ServiceBusConnection")] 
        ServiceBusReceivedMessage message,
        FunctionContext context)
    {
        try
        {
            if (message.Body == null)
            {
                return;
            }

            var messageBody = message.Body.ToString();
            if (string.IsNullOrWhiteSpace(messageBody))
            {
                return;
            }

            // Filtrar por ApiSource si está presente en las propiedades del mensaje
            var apiSource = message.ApplicationProperties.ContainsKey("ApiSource") 
                ? message.ApplicationProperties["ApiSource"]?.ToString() 
                : null;

            // Si ApiSource está presente y no es "Usuarios", ignorar el mensaje
            if (!string.IsNullOrWhiteSpace(apiSource) && 
                !apiSource.Equals("Usuarios", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Mensaje ignorado: ApiSource={ApiSource} no corresponde a Usuarios", apiSource);
                return;
            }

            var evento = JsonSerializer.Deserialize<ExportJobEvent>(
                messageBody,
                new JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true 
                });

            if (evento == null)
            {
                return;
            }

            // Establecer ApiSource si no está presente
            if (string.IsNullOrWhiteSpace(evento.ApiSource))
            {
                evento.ApiSource = "Usuarios";
            }

            // Establecer JobType si no está presente
            if (string.IsNullOrWhiteSpace(evento.JobType))
            {
                evento.JobType = "BulkLoad";
            }

            await _notificarUseCase.HandleAsync(evento, context.CancellationToken);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error de deserialización JSON (BulkLoad). MessageId: {MessageId}", message.MessageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar evento (BulkLoad). MessageId: {MessageId}", message.MessageId);
            throw;
        }
    }
}