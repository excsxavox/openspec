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

    [Function("NotifyExportJob")]
    public async Task Run(
        [ServiceBusTrigger("export-events-topic", "signalr-notify-sub", Connection = "ServiceBusConnection")] 
        ServiceBusReceivedMessage message,
        FunctionContext context)
    {
        _logger.LogInformation("Evento recibido desde Service Bus Topic. MessageId: {MessageId}", message.MessageId);

        try
        {
            var messageBody = message.Body.ToString();
            _logger.LogDebug("Contenido del mensaje: {MessageBody}", messageBody);

            var evento = JsonSerializer.Deserialize<ExportJobEvent>(
                messageBody,
                new JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true 
                });

            if (evento == null)
            {
                _logger.LogWarning("No se pudo deserializar el evento. MessageId: {MessageId}", message.MessageId);
                return;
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
            throw; // Reintentar el mensaje
        }
    }
}