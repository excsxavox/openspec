using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Entidades;
using Reportes.Dominio.Repositorios;

namespace Reportes.Infraestructura.Workers;

/// <summary>
/// Background worker que procesa jobs de exportación en cola
/// </summary>
public class ExportJobWorker : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ExportJobWorker> _logger;
    private readonly TimeSpan _pollingInterval = TimeSpan.FromSeconds(5);

    public ExportJobWorker(
        IServiceProvider serviceProvider,
        ILogger<ExportJobWorker> logger)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("ExportJobWorker iniciado");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcesarJobsPendientesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el ciclo de procesamiento de jobs");
            }

            await Task.Delay(_pollingInterval, stoppingToken);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("ExportJobWorker detenido");
        }
    }

    private async Task ProcesarJobsPendientesAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var jobRepositorio = scope.ServiceProvider.GetRequiredService<IExportJobRepositorio>();
        var exportService = scope.ServiceProvider.GetRequiredService<ExportService>();
        var blobStorageService = scope.ServiceProvider.GetRequiredService<IBlobStorageService>();

        var jobsPendientes = await jobRepositorio.ObtenerJobsPendientesAsync(cancellationToken);

        foreach (var job in jobsPendientes)
        {
            if (job.Estado == EstadoExportJob.EnCola)
            {
                await ProcesarJobAsync(job, jobRepositorio, exportService, blobStorageService, cancellationToken);
            }
        }
    }

    private async Task ProcesarJobAsync(
        ExportJob job,
        IExportJobRepositorio jobRepositorio,
        ExportService exportService,
        IBlobStorageService blobStorageService,
        CancellationToken cancellationToken)
    {
        try
        {
            // Marcar como procesando
            job.Estado = EstadoExportJob.Procesando;
            job.FechaInicio = DateTime.UtcNow;
            job.Progreso = 10;
            job.Mensaje = "Iniciando generación del archivo...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Procesando job: {JobId}, Tipo: {TipoReporte}", job.Id, job.TipoReporte);
            }

            // Deserializar filtros según el tipo de reporte
            var filtrosJson = JsonDocument.Parse(job.FiltrosJson);
            byte[] archivoBytes;

            job.Progreso = 30;
            job.Mensaje = "Obteniendo datos del reporte...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);

            // Generar el archivo según el tipo de reporte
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
                        ? JsonSerializer.Deserialize<Dictionary<string, string>>(job.ColumnMappingsJson, JsonOptions)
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
                        ? JsonSerializer.Deserialize<Dictionary<string, string>>(job.ColumnMappingsJson, JsonOptions)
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

            // Generar nombre de archivo único con timestamp
            var extension = Path.GetExtension(job.NombreArchivo);
            var nombreSinExtension = Path.GetFileNameWithoutExtension(job.NombreArchivo);
            var nombreArchivoFinal = $"{nombreSinExtension}-{DateTime.UtcNow:yyyyMMddHHmmss}{extension}";

            // Subir a Blob Storage
            var rutaBlob = await blobStorageService.SubirArchivoAsync(
                nombreArchivoFinal,
                archivoBytes,
                "export-jobs",
                cancellationToken);

            job.Progreso = 90;
            job.Mensaje = "Generando URL de descarga...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);

            // Generar URL SAS (válida por 24 horas)
            var urlSas = await blobStorageService.GenerarUrlSasAsync(
                rutaBlob,
                minutosExpiracion: 1440, // 24 horas
                cancellationToken);

            // Actualizar job como completado
            job.Estado = EstadoExportJob.Completado;
            job.FechaFinalizacion = DateTime.UtcNow;
            job.Progreso = 100;
            job.Mensaje = "Exportación completada exitosamente";
            job.UrlDescarga = urlSas;
            job.TamañoBytes = archivoBytes.Length;
            job.NombreArchivoGenerado = nombreArchivoFinal;
            job.RutaBlob = rutaBlob;

            await jobRepositorio.ActualizarAsync(job, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar job: {JobId}", job.Id);

            job.Estado = EstadoExportJob.Fallido;
            job.FechaFinalizacion = DateTime.UtcNow;
            job.Mensaje = $"Error: {ex.Message}";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
        }
    }
}