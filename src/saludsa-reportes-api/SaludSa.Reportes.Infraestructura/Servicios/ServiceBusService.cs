using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Reportes.Infraestructura.Servicios;

public class ServiceBusService
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _exportJobsSender;
    private readonly ServiceBusSender _eventsTopicSender;
    private readonly ILogger<ServiceBusService> _logger;

    public ServiceBusService(
        IConfiguration configuration,
        ILogger<ServiceBusService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        var connectionString = configuration["ServiceBus:ConnectionString"]
            ?? throw new InvalidOperationException("ServiceBus:ConnectionString no está configurado");

        _client = new ServiceBusClient(connectionString);
        _exportJobsSender = _client.CreateSender(configuration["ServiceBus:ExportJobsQueue"] ?? "export-jobs-queue");
        _eventsTopicSender = _client.CreateSender(configuration["ServiceBus:ExportEventsTopic"] ?? "export-events-topic");
    }

    /// <summary>
    /// Envía un job a la cola para procesamiento
    /// </summary>
    public async Task EnviarJobParaProcesarAsync(string jobId, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = new ServiceBusMessage(jobId)
            {
                MessageId = jobId,
                Subject = "ExportJob"
            };

            await _exportJobsSender.SendMessageAsync(message, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Job enviado a cola de procesamiento: {JobId}", jobId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar job a cola: {JobId}", jobId);
            throw new InvalidOperationException($"Error al enviar job '{jobId}' a la cola de procesamiento. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <summary>
    /// Publica un evento de progreso al Topic
    /// </summary>
    public async Task PublicarEventoProgresoAsync(
        string jobId,
        string estado,
        int progreso,
        string? mensaje = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var evento = new
            {
                tipoEvento = "Progreso",
                jobId,
                estado,
                progreso,
                mensaje,
                timestamp = DateTime.UtcNow
            };

            var message = new ServiceBusMessage(JsonSerializer.Serialize(evento))
            {
                MessageId = $"{jobId}-progreso-{DateTime.UtcNow:yyyyMMddHHmmss}",
                Subject = "ExportJob.Progreso",
                ApplicationProperties = 
                { 
                    { "EventType", "Progreso" },
                    { "ApiSource", "Reportes" },
                    { "JobType", "Export" }
                }
            };

            await _eventsTopicSender.SendMessageAsync(message, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Evento de progreso publicado: JobId={JobId}, Progreso={Progreso}%", jobId, progreso);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al publicar evento de progreso: {JobId}", jobId);
            // No lanzar excepción, es solo un evento
        }
    }

    /// <summary>
    /// Publica un evento de completado al Topic
    /// </summary>
    public async Task PublicarEventoCompletadoAsync(
        string jobId,
        string urlDescarga,
        string nombreArchivo,
        long tamañoBytes,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var evento = new
            {
                tipoEvento = "Completado",
                jobId,
                urlDescarga,
                nombreArchivo,
                tamañoBytes,
                timestamp = DateTime.UtcNow
            };

            var message = new ServiceBusMessage(JsonSerializer.Serialize(evento))
            {
                MessageId = $"{jobId}-completado-{DateTime.UtcNow:yyyyMMddHHmmss}",
                Subject = "ExportJob.Completado",
                ApplicationProperties = 
                { 
                    { "EventType", "Completado" },
                    { "ApiSource", "Reportes" },
                    { "JobType", "Export" }
                }
            };

            await _eventsTopicSender.SendMessageAsync(message, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Evento de completado publicado: JobId={JobId}, Archivo={NombreArchivo}", jobId, nombreArchivo);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al publicar evento de completado: {JobId}", jobId);
        }
    }

    /// <summary>
    /// Publica un evento de fallo al Topic
    /// </summary>
    public async Task PublicarEventoFallidoAsync(
        string jobId,
        string mensajeError,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var evento = new
            {
                tipoEvento = "Fallido",
                jobId,
                mensaje = mensajeError,
                timestamp = DateTime.UtcNow
            };

            var message = new ServiceBusMessage(JsonSerializer.Serialize(evento))
            {
                MessageId = $"{jobId}-fallido-{DateTime.UtcNow:yyyyMMddHHmmss}",
                Subject = "ExportJob.Fallido",
                ApplicationProperties = 
                { 
                    { "EventType", "Fallido" },
                    { "ApiSource", "Reportes" },
                    { "JobType", "Export" }
                }
            };

            await _eventsTopicSender.SendMessageAsync(message, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Evento de fallo publicado: JobId={JobId}, Error={Error}", jobId, mensajeError);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al publicar evento de fallo: {JobId}", jobId);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _exportJobsSender.DisposeAsync();
        await _eventsTopicSender.DisposeAsync();
        await _client.DisposeAsync();
    }
}