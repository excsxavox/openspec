using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de Service Bus para eventos de carga masiva.
/// </summary>
public class BulkLoadServiceBusService : IBulkLoadServiceBusService
{
    private const string JobTypeKey = "JobType";
    private const string BulkLoadValue = "BulkLoad";
    private const string BulkLoadJobSubject = "BulkLoadJob";

    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _bulkLoadJobsSender;
    private readonly ServiceBusSender _eventsTopicSender;
    private readonly ILoggerPort _loggerEventGrid;

    public BulkLoadServiceBusService(
        IConfiguration configuration,
        ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        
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
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al enviar job a cola: {jobId}", ex);
            throw new ErrorOperacionException($"Error al enviar job de carga masiva '{jobId}' a la cola de Service Bus.", ex);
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
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al publicar evento de progreso: {request.JobId}", ex);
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
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al publicar evento de completado: {jobId}", ex);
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
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al publicar evento de fallo: {jobId}", ex);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _bulkLoadJobsSender.DisposeAsync();
        await _eventsTopicSender.DisposeAsync();
        await _client.DisposeAsync();
    }
}