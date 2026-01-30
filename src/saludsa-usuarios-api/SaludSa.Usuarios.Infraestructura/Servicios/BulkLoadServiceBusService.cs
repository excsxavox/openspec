using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

public class BulkLoadServiceBusService
{
    private const string JobTypeKey = "JobType";
    private const string BulkLoadValue = "BulkLoad";
    private const string BulkLoadJobSubject = "BulkLoadJob";

    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _bulkLoadJobsSender;
    private readonly ServiceBusSender _eventsTopicSender;
    private readonly ILogger<BulkLoadServiceBusService> _logger;

    public BulkLoadServiceBusService(
        IConfiguration configuration,
        ILogger<BulkLoadServiceBusService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        var connectionString = configuration["ServiceBus:ConnectionString"]
            ?? throw new InvalidOperationException("ServiceBus:ConnectionString no está configurado");

        _client = new ServiceBusClient(connectionString);
        _bulkLoadJobsSender = _client.CreateSender(configuration["ServiceBus:BulkLoadJobsQueue"] ?? "bulk-load-jobs-queue");
        _eventsTopicSender = _client.CreateSender(configuration["ServiceBus:BulkLoadEventsTopic"] ?? "export-events-topic");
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
                Subject = BulkLoadJobSubject,
                ApplicationProperties = { { JobTypeKey, BulkLoadValue } }
            };

            await _bulkLoadJobsSender.SendMessageAsync(message, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Job de carga masiva enviado: {JobId}", jobId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar job a cola: {JobId}", jobId);
            throw new InvalidOperationException($"Error al enviar job de carga masiva '{jobId}' a la cola de Service Bus. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <summary>
    /// Publica un evento de progreso al Topic
    /// </summary>
    public async Task PublicarEventoProgresoAsync(
        PublicarEventoProgresoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var evento = new
            {
                tipoEvento = "Progreso",
                jobId = request.JobId,
                estado = request.Estado,
                progreso = request.Progreso,
                totalFilas = request.TotalFilas,
                filasExitosas = request.FilasExitosas,
                filasConErrores = request.FilasConErrores,
                mensaje = request.Mensaje,
                pasosProgreso = request.PasosProgreso ?? new List<ProgresoPasoDto>(),
                timestamp = DateTime.UtcNow
            };

            var message = new ServiceBusMessage(JsonSerializer.Serialize(evento))
            {
                MessageId = $"{request.JobId}-progreso-{DateTime.UtcNow:yyyyMMddHHmmss}",
                Subject = $"{BulkLoadJobSubject}.Progreso",
                ApplicationProperties = 
                { 
                    { "EventType", "Progreso" },
                    { "ApiSource", "Usuarios" },
                    { JobTypeKey, BulkLoadValue }
                }
            };

            await _eventsTopicSender.SendMessageAsync(message, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Evento de progreso publicado: JobId={JobId}, Progreso={Progreso}%", request.JobId, request.Progreso);
            }
        }
        catch (ServiceBusException sbEx) when (sbEx.Reason == ServiceBusFailureReason.MessagingEntityNotFound)
        {
            // El topic no existe - es un problema de configuración, no crítico
            _logger.LogWarning(sbEx, "No se pudo publicar evento de progreso: el topic de eventos no existe. JobId={JobId}. " +
                "Esto no afecta el procesamiento del job. Verifique la configuración del topic 'export-events-topic' en Service Bus.", request.JobId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al publicar evento de progreso: {JobId}", request.JobId);
            // No lanzar excepción, es solo un evento
        }
    }

    /// <summary>
    /// Publica un evento de completado al Topic
    /// </summary>
    public async Task PublicarEventoCompletadoAsync(
        string jobId,
        int totalFilas,
        int filasExitosas,
        int filasConErrores,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var evento = new
            {
                tipoEvento = "Completado",
                jobId,
                totalFilas,
                filasExitosas,
                filasConErrores,
                timestamp = DateTime.UtcNow
            };

            var message = new ServiceBusMessage(JsonSerializer.Serialize(evento))
            {
                MessageId = $"{jobId}-completado-{DateTime.UtcNow:yyyyMMddHHmmss}",
                Subject = $"{BulkLoadJobSubject}.Completado",
                ApplicationProperties = 
                { 
                    { "EventType", "Completado" },
                    { "ApiSource", "Usuarios" },
                    { JobTypeKey, BulkLoadValue }
                }
            };

            await _eventsTopicSender.SendMessageAsync(message, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Evento de completado publicado: JobId={JobId}", jobId);
            }
        }
        catch (ServiceBusException sbEx) when (sbEx.Reason == ServiceBusFailureReason.MessagingEntityNotFound)
        {
            // El topic no existe - es un problema de configuración, no crítico
            _logger.LogWarning(sbEx, "No se pudo publicar evento de completado: el topic de eventos no existe. JobId={JobId}. " +
                "Esto no afecta el procesamiento del job. Verifique la configuración del topic 'export-events-topic' en Service Bus.", jobId);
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
        List<ErrorValidacionDto>? errores = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var evento = new
            {
                tipoEvento = "Fallido",
                jobId,
                mensaje = mensajeError,
                errores,
                timestamp = DateTime.UtcNow
            };

            var message = new ServiceBusMessage(JsonSerializer.Serialize(evento))
            {
                MessageId = $"{jobId}-fallido-{DateTime.UtcNow:yyyyMMddHHmmss}",
                Subject = $"{BulkLoadJobSubject}.Fallido",
                ApplicationProperties = 
                { 
                    { "EventType", "Fallido" },
                    { "ApiSource", "Usuarios" },
                    { JobTypeKey, BulkLoadValue }
                }
            };

            await _eventsTopicSender.SendMessageAsync(message, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Evento de fallo publicado: JobId={JobId}, Error={Error}", jobId, mensajeError);
            }
        }
        catch (ServiceBusException sbEx) when (sbEx.Reason == ServiceBusFailureReason.MessagingEntityNotFound)
        {
            // El topic no existe - es un problema de configuración, no crítico
            _logger.LogWarning(sbEx, "No se pudo publicar evento de fallo: el topic de eventos no existe. JobId={JobId}. " +
                "Esto no afecta el procesamiento del job. Verifique la configuración del topic 'export-events-topic' en Service Bus.", jobId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al publicar evento de fallo: {JobId}", jobId);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _bulkLoadJobsSender.DisposeAsync();
        await _eventsTopicSender.DisposeAsync();
        await _client.DisposeAsync();
    }
}