using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.LoggingFunction.Application.UseCases;
using System.Text.Json;
using Azure.Messaging.EventGrid;

namespace SaludSa.LoggingFunction.Function;

/// <summary>
/// Azure Function que procesa eventos de Event Grid (logging y auditoría) y los persiste en la tabla unificada AuditoriaEventos.
/// Recibe eventos tipo "log.operacional" y "auditoria.reporte" (y otros auditoria.*).
/// </summary>
public class FnLoggingProcesar
{
    private readonly ILogger<FnLoggingProcesar> _logger;
    private readonly ProcesarLogUseCase _procesarLogUseCase;

    /// <summary>
    /// Inicializa la función de procesamiento de eventos de Event Grid.
    /// </summary>
    /// <param name="logger">Logger para trazas y errores.</param>
    /// <param name="procesarLogUseCase">Caso de uso que envía a Application Insights y persiste en Table Storage.</param>
    public FnLoggingProcesar(ILogger<FnLoggingProcesar> logger, ProcesarLogUseCase procesarLogUseCase)
    {
        _logger = logger;
        _procesarLogUseCase = procesarLogUseCase;
    }

    /// <summary>
    /// Procesa un evento de Event Grid: deserializa según EventType (log.operacional, auditoria.reporte, auditoria.cambio.critico) y delega en el caso de uso.
    /// </summary>
    /// <param name="eventGridEvent">Evento recibido de Event Grid.</param>
    /// <returns>Tarea que finaliza cuando el evento se ha procesado o ignorado.</returns>
    [Function("FnLoggingProcesar")]
    public async Task Run([EventGridTrigger] EventGridEvent eventGridEvent)
    {
        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        try
        {
            if (string.Equals(eventGridEvent.EventType, "auditoria.reporte", StringComparison.OrdinalIgnoreCase))
            {
                var reporteEvent = eventGridEvent.Data.ToObjectFromJson<ReporteEvento>(jsonOptions);
                if (reporteEvent == null)
                {
                    if (_logger.IsEnabled(LogLevel.Information))
                    {
                        _logger.LogInformation("No se pudo deserializar auditoria.reporte, se ignora. EventId={EventId}, Data={EventData}",
                            eventGridEvent.Id, eventGridEvent.Data?.ToString());
                    }
                    return;
                }
                if (string.IsNullOrEmpty(reporteEvent.CorrelacionId))
                    reporteEvent.CorrelacionId = eventGridEvent.Id;
                if (reporteEvent.FechaEvento == default)
                    reporteEvent.FechaEvento = eventGridEvent.EventTime.UtcDateTime;
                await _procesarLogUseCase.HandleAuditoriaReporteAsync(reporteEvent);
                return;
            }

            if (string.Equals(eventGridEvent.EventType, "log.operacional", StringComparison.OrdinalIgnoreCase))
            {
                var logEvent = eventGridEvent.Data.ToObjectFromJson<LogEvento>(jsonOptions);
                if (logEvent == null)
                {
                    _logger.LogError("No se pudo deserializar evento de log. Data: {EventData}",
                        eventGridEvent.Data.ToString());
                    return;
                }
                if (string.IsNullOrEmpty(logEvent.CorrelacionId))
                    logEvent.CorrelacionId = eventGridEvent.Id;
                if (logEvent.FechaEvento == default)
                    logEvent.FechaEvento = eventGridEvent.EventTime.UtcDateTime;
                await _procesarLogUseCase.HandleAsync(logEvent);
                return;
            }

            if (string.Equals(eventGridEvent.EventType, "auditoria.cambio.critico", StringComparison.OrdinalIgnoreCase))
            {
                var cambioEvent = eventGridEvent.Data.ToObjectFromJson<CambioCriticoEvento>(jsonOptions);
                if (cambioEvent == null)
                {
                    if (_logger.IsEnabled(LogLevel.Information))
                    {
                        _logger.LogInformation("No se pudo deserializar auditoria.cambio.critico, se ignora. EventId={EventId}", eventGridEvent.Id);
                    }
                    return;
                }
                if (string.IsNullOrEmpty(cambioEvent.CorrelacionId))
                    cambioEvent.CorrelacionId = eventGridEvent.Id;
                if (cambioEvent.FechaEvento == default)
                    cambioEvent.FechaEvento = eventGridEvent.EventTime.UtcDateTime;
                await _procesarLogUseCase.HandleAuditoriaCambioCriticoAsync(cambioEvent);
                return;
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("EventType no manejado, se ignora. EventType={EventType}, EventId={EventId}",
                    eventGridEvent.EventType, eventGridEvent.Id);
            }
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al procesar evento de Event Grid. EventType={EventType}, EventId={EventId}",
                    eventGridEvent.EventType, eventGridEvent.Id);
            }
        }
    }
}


