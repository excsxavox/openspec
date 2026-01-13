using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

public class BulkLoadServiceBusService
{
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
                Subject = "BulkLoadJob",
                ApplicationProperties = { { "JobType", "BulkLoad" } }
            };

            await _bulkLoadJobsSender.SendMessageAsync(message, cancellationToken);
            _logger.LogInformation("Job de carga masiva enviado: {JobId}", jobId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar job a cola: {JobId}", jobId);
            throw;
        }
    }

    /// <summary>
    /// Publica un evento de progreso al Topic
    /// </summary>
    public async Task PublicarEventoProgresoAsync(
        string jobId,
        string estado,
        int progreso,
        int totalFilas,
        int filasExitosas,
        int filasConErrores,
        string? mensaje = null,
        List<ProgresoPasoDto>? pasosProgreso = null,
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
                totalFilas,
                filasExitosas,
                filasConErrores,
                mensaje,
                pasosProgreso = pasosProgreso ?? new List<ProgresoPasoDto>(),
                timestamp = DateTime.UtcNow
            };

            var message = new ServiceBusMessage(JsonSerializer.Serialize(evento))
            {
                MessageId = $"{jobId}-progreso-{DateTime.UtcNow:yyyyMMddHHmmss}",
                Subject = "BulkLoadJob.Progreso",
                ApplicationProperties = 
                { 
                    { "EventType", "Progreso" },
                    { "ApiSource", "Usuarios" },
                    { "JobType", "BulkLoad" }
                }
            };

            await _eventsTopicSender.SendMessageAsync(message, cancellationToken);
            _logger.LogDebug("Evento de progreso publicado: JobId={JobId}, Progreso={Progreso}%", jobId, progreso);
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
                Subject = "BulkLoadJob.Completado",
                ApplicationProperties = 
                { 
                    { "EventType", "Completado" },
                    { "ApiSource", "Usuarios" },
                    { "JobType", "BulkLoad" }
                }
            };

            await _eventsTopicSender.SendMessageAsync(message, cancellationToken);
            _logger.LogInformation("Evento de completado publicado: JobId={JobId}, Exitosas={Exitosas}, Errores={Errores}", 
                jobId, filasExitosas, filasConErrores);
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
                Subject = "BulkLoadJob.Fallido",
                ApplicationProperties = 
                { 
                    { "EventType", "Fallido" },
                    { "ApiSource", "Usuarios" },
                    { "JobType", "BulkLoad" }
                }
            };

            await _eventsTopicSender.SendMessageAsync(message, cancellationToken);
            _logger.LogWarning("Evento de fallo publicado: JobId={JobId}, Error={Error}", jobId, mensajeError);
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