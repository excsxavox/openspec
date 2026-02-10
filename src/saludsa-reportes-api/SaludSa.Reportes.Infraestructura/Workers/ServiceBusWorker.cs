using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Entidades;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Servicios;
using Microsoft.Extensions.Configuration;

namespace Reportes.Infraestructura.Workers;

/// <summary>
/// Worker que consume mensajes de Service Bus Queue para procesar export jobs
/// </summary>
public class ServiceBusWorker : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ServiceBusWorker> _logger;
    private readonly IConfiguration _configuration;
    private ServiceBusProcessor? _processor;

    public ServiceBusWorker(
        IServiceProvider serviceProvider,
        ILogger<ServiceBusWorker> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connectionString = _configuration["ServiceBus:ConnectionString"];
        
        // Si no hay cadena de conexión configurada, el worker no se inicia (útil para desarrollo local)
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("ServiceBus:ConnectionString no está configurado. ServiceBusWorker no se iniciará. " +
                    "Esto es normal en desarrollo local si no se usa Service Bus.");
            }
            
            // Esperar indefinidamente sin hacer nada, pero respondiendo a la cancelación
            try
            {
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Esperado cuando se cancela
            }
            return;
        }

        var queueName = _configuration["ServiceBus:ExportJobsQueue"] ?? "export-jobs-queue";

        var client = new ServiceBusClient(connectionString);
        _processor = client.CreateProcessor(queueName, new ServiceBusProcessorOptions
        {
            MaxConcurrentCalls = 3, // Procesar hasta 3 jobs simultáneamente
            AutoCompleteMessages = false // Completar manualmente después de procesar
        });

        _processor.ProcessMessageAsync += ProcesarMensajeAsync;
        _processor.ProcessErrorAsync += ProcesarErrorAsync;

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("ServiceBusWorker iniciado, escuchando cola: {QueueName}", queueName);
        }

        await _processor.StartProcessingAsync(stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Esperado cuando se cancela
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("ServiceBusWorker detenido");
        }
    }

    private async Task ProcesarMensajeAsync(ProcessMessageEventArgs args)
    {
        var jobId = args.Message.Body.ToString();
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Procesando job desde Service Bus: {JobId}", jobId);
        }

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var jobRepositorio = scope.ServiceProvider.GetRequiredService<IExportJobRepositorio>();
            var exportService = scope.ServiceProvider.GetRequiredService<ExportService>();
            var blobStorageService = scope.ServiceProvider.GetRequiredService<IBlobStorageService>();
            var serviceBusService = scope.ServiceProvider.GetRequiredService<ServiceBusService>();

            var job = await jobRepositorio.ObtenerPorIdAsync(jobId, args.CancellationToken);
            if (job == null)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Job no encontrado: {JobId}", jobId);
                }
                await args.CompleteMessageAsync(args.Message, args.CancellationToken);
                return;
            }

            await ProcesarJobAsync(job, jobRepositorio, exportService, blobStorageService, serviceBusService, args.CancellationToken);

            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar job desde Service Bus: {JobId}", jobId);
            await args.AbandonMessageAsync(args.Message, cancellationToken: args.CancellationToken);
        }
    }

    private Task ProcesarErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Error en Service Bus Processor: {ErrorSource}", args.ErrorSource);
        return Task.CompletedTask;
    }

    private async Task ProcesarJobAsync(
        ExportJob job,
        IExportJobRepositorio jobRepositorio,
        ExportService exportService,
        IBlobStorageService blobStorageService,
        ServiceBusService serviceBusService,
        CancellationToken cancellationToken)
    {
        try
        {
            job.Estado = EstadoExportJob.Procesando;
            job.FechaInicio = DateTime.UtcNow;
            job.Progreso = 10;
            job.Mensaje = "Iniciando generación del archivo...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(job.Id, job.Estado.ToString(), job.Progreso, job.Mensaje, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Procesando job: {JobId}, Tipo: {TipoReporte}", job.Id, job.TipoReporte);
            }

            var filtrosJson = JsonDocument.Parse(job.FiltrosJson);
            byte[] archivoBytes;

            job.Progreso = 30;
            job.Mensaje = "Obteniendo datos del reporte...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(job.Id, job.Estado.ToString(), job.Progreso, job.Mensaje, cancellationToken);

            if (job.TipoReporte == TipoReporte.Ventas)
            {
                var request = JsonSerializer.Deserialize<ReporteVentasExportarRequest>(
                    job.FiltrosJson,
                    JsonOptions);

                if (request == null)
                {
                    throw new InvalidOperationException("No se pudieron deserializar los filtros del reporte de ventas");
                }

                var exportRequest = new ExportarReporteRequest(
                    TipoExportacion: job.TipoExportacion,
                    NombreReporte: job.NombreReporte,
                    NombreArchivo: job.NombreArchivo,
                    Filtros: filtrosJson.RootElement,
                    SponsorId: job.SponsorId,
                    ColumnMappings: job.ColumnMappingsJson != null
                        ? JsonSerializer.Deserialize<Dictionary<string, string>>(job.ColumnMappingsJson!, JsonOptions)
                        : null
                );

                var (bytesVentas, _) = await exportService.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(
                    TipoReporte.Ventas,
                    exportRequest,
                    cancellationToken);
                archivoBytes = bytesVentas;
            }
            else if (job.TipoReporte == TipoReporte.Totales)
            {
                var request = JsonSerializer.Deserialize<ReporteTotalExportarRequest>(
                    job.FiltrosJson,
                    JsonOptions);

                if (request == null)
                {
                    throw new InvalidOperationException("No se pudieron deserializar los filtros del reporte total");
                }

                var exportRequest = new ExportarReporteRequest(
                    TipoExportacion: job.TipoExportacion,
                    NombreReporte: job.NombreReporte,
                    NombreArchivo: job.NombreArchivo,
                    Filtros: filtrosJson.RootElement,
                    SponsorId: job.SponsorId,
                    ColumnMappings: job.ColumnMappingsJson != null
                        ? JsonSerializer.Deserialize<Dictionary<string, string>>(job.ColumnMappingsJson!, JsonOptions)
                        : null
                );

                var (bytesTotales, _) = await exportService.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
                    TipoReporte.Totales,
                    exportRequest,
                    cancellationToken);
                archivoBytes = bytesTotales;
            }
            else
            {
                throw new NotSupportedException($"Tipo de reporte no soportado: {job.TipoReporte}");
            }

            job.Progreso = 70;
            job.Mensaje = "Subiendo archivo a Blob Storage...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(job.Id, job.Estado.ToString(), job.Progreso, job.Mensaje, cancellationToken);

            var extension = Path.GetExtension(job.NombreArchivo);
            var nombreSinExtension = Path.GetFileNameWithoutExtension(job.NombreArchivo);
            var nombreArchivoFinal = $"{nombreSinExtension}-{DateTime.UtcNow:yyyyMMddHHmmss}{extension}";

            var rutaBlob = await blobStorageService.SubirArchivoAsync(
                nombreArchivoFinal,
                archivoBytes,
                "export-jobs",
                cancellationToken);

            job.Progreso = 90;
            job.Mensaje = "Generando URL de descarga...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(job.Id, job.Estado.ToString(), job.Progreso, job.Mensaje, cancellationToken);

            var urlSas = await blobStorageService.GenerarUrlSasAsync(
                rutaBlob,
                minutosExpiracion: 1440,
                cancellationToken);

            job.Estado = EstadoExportJob.Completado;
            job.FechaFinalizacion = DateTime.UtcNow;
            job.Progreso = 100;
            job.Mensaje = "Exportación completada exitosamente";
            job.UrlDescarga = urlSas;
            job.TamañoBytes = archivoBytes.Length;
            job.NombreArchivoGenerado = nombreArchivoFinal;
            job.RutaBlob = rutaBlob;

            await jobRepositorio.ActualizarAsync(job, cancellationToken);

            await serviceBusService.PublicarEventoCompletadoAsync(
                job.Id,
                urlSas,
                nombreArchivoFinal,
                archivoBytes.Length,
                cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Job completado: {JobId}, Archivo: {NombreArchivo}",
                    job.Id, nombreArchivoFinal);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar job: {JobId}", job.Id);

            job.Estado = EstadoExportJob.Fallido;
            job.FechaFinalizacion = DateTime.UtcNow;
            job.Mensaje = $"Error: {ex.Message}";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);

            await serviceBusService.PublicarEventoFallidoAsync(job.Id, ex.Message, cancellationToken);
            throw new InvalidOperationException($"Error al procesar job '{job.Id}' de tipo '{job.TipoReporte}'. Ver excepción interna para más detalles.", ex);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor != null)
        {
            await _processor.StopProcessingAsync(cancellationToken);
            await _processor.DisposeAsync();
        }
        await base.StopAsync(cancellationToken);
    }
}