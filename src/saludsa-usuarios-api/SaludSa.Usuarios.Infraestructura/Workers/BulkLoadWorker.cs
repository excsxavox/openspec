using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Infraestructura.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.Workers;

/// <summary>
/// Worker que consume mensajes de Service Bus Queue para procesar jobs de carga masiva
/// </summary>
public class BulkLoadWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BulkLoadWorker> _logger;
    private readonly IConfiguration _configuration;
    private ServiceBusProcessor? _processor;

    public BulkLoadWorker(
        IServiceProvider serviceProvider,
        ILogger<BulkLoadWorker> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connectionString = _configuration["ServiceBus:ConnectionString"]
            ?? throw new InvalidOperationException("ServiceBus:ConnectionString no está configurado");

        var queueName = _configuration["ServiceBus:BulkLoadJobsQueue"] ?? "bulk-load-jobs-queue";

        var client = new ServiceBusClient(connectionString);
        _processor = client.CreateProcessor(queueName, new ServiceBusProcessorOptions
        {
            MaxConcurrentCalls = 2, // Procesar hasta 2 jobs simultáneamente
            AutoCompleteMessages = false // Completar manualmente después de procesar
        });

        _processor.ProcessMessageAsync += ProcesarMensajeAsync;
        _processor.ProcessErrorAsync += ProcesarErrorAsync;

        _logger.LogInformation("BulkLoadWorker iniciado, escuchando cola: {QueueName}", queueName);

        await _processor.StartProcessingAsync(stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Esperado cuando se cancela
        }

        _logger.LogInformation("BulkLoadWorker detenido");
    }

    private async Task ProcesarMensajeAsync(ProcessMessageEventArgs args)
    {
        var jobId = args.Message.Body.ToString();
        _logger.LogInformation("Procesando job de carga masiva desde Service Bus: {JobId}", jobId);

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var jobRepositorio = scope.ServiceProvider.GetRequiredService<IBulkLoadJobRepositorio>();
            var excelService = scope.ServiceProvider.GetRequiredService<ExcelBulkLoadService>();
            var blobStorageService = scope.ServiceProvider.GetRequiredService<IBlobStorageService>();
            var serviceBusService = scope.ServiceProvider.GetRequiredService<BulkLoadServiceBusService>();
            var crearUsuarioCasoDeUso = scope.ServiceProvider.GetRequiredService<CrearUsuarioCasoDeUso>();
            var mapperService = scope.ServiceProvider.GetRequiredService<BulkLoadMapperService>();

            var job = await jobRepositorio.ObtenerPorIdAsync(jobId, args.CancellationToken);
            if (job == null)
            {
                _logger.LogWarning("Job no encontrado: {JobId}", jobId);
                await args.CompleteMessageAsync(args.Message, args.CancellationToken);
                return;
            }

            await ProcesarJobAsync(job, jobRepositorio, excelService, blobStorageService, serviceBusService, crearUsuarioCasoDeUso, mapperService, args.CancellationToken);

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
        BulkLoadJob job,
        IBulkLoadJobRepositorio jobRepositorio,
        ExcelBulkLoadService excelService,
        IBlobStorageService blobStorageService,
        BulkLoadServiceBusService serviceBusService,
        CrearUsuarioCasoDeUso crearUsuarioCasoDeUso,
        BulkLoadMapperService mapperService,
        CancellationToken cancellationToken)
    {
        try
        {
            // Actualizar estado a Procesando
            job.Estado = EstadoBulkLoadJob.Procesando;
            job.FechaInicio = DateTime.UtcNow;
            job.Progreso = 5;
            job.Mensaje = "Iniciando procesamiento del archivo Excel...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, 0, 0, 0, job.Mensaje, cancellationToken);

            _logger.LogInformation("Procesando job: {JobId}, Archivo: {Archivo}", job.Id, job.NombreArchivo);

            // Paso 1: Descargar Excel desde Blob Storage
            job.Progreso = 10;
            job.Mensaje = "Descargando archivo Excel desde Blob Storage...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, 0, 0, 0, job.Mensaje, cancellationToken);

            Stream excelStream;
            try
            {
                excelStream = await blobStorageService.DescargarArchivoAsync(job.RutaBlob, cancellationToken);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error al descargar el archivo Excel: {ex.Message}", ex);
            }

            // Paso 2: Leer Excel (hoja 3)
            job.Progreso = 20;
            job.Mensaje = "Leyendo archivo Excel...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, 0, 0, 0, job.Mensaje, cancellationToken);

            List<FilaCargaMasivaDto> filas;
            try
            {
                filas = await excelService.LeerExcelAsync(excelStream, cancellationToken);
                job.TotalFilas = filas.Count;
            }
            finally
            {
                await excelStream.DisposeAsync();
            }

            if (filas.Count == 0)
            {
                throw new InvalidOperationException("El archivo Excel no contiene filas de datos");
            }

            // Paso 3: Validar filas usando Chain of Responsibility
            job.Progreso = 30;
            job.Mensaje = $"Validando {filas.Count} filas...";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoProgresoAsync(
                job.Id, job.Estado.ToString(), job.Progreso, job.TotalFilas, 0, 0, job.Mensaje, cancellationToken);

            var resultadosValidacion = excelService.ValidarFilas(filas);
            var filasValidadas = resultadosValidacion
                .Where(r => r.EsValida)
                .Select(r => filas.First(f => f.NumeroFila == r.NumeroFila))
                .ToList();

            var filasConErrores = resultadosValidacion
                .Where(r => !r.EsValida)
                .ToList();

            job.FilasConErrores = filasConErrores.Count;
            job.FilasExitosas = filasValidadas.Count;

            // Guardar errores como JSON
            if (filasConErrores.Any())
            {
                var erroresDto = filasConErrores
                    .SelectMany(r => r.Errores.Select(e => new ErrorValidacionDto(r.NumeroFila, "Validación", e)))
                    .ToList();
                job.ErroresJson = JsonSerializer.Serialize(erroresDto);
            }

            // Paso 4: Procesar filas válidas
            if (filasValidadas.Any())
            {
                job.Progreso = 50;
                job.Mensaje = $"Procesando {filasValidadas.Count} filas válidas...";
                await jobRepositorio.ActualizarAsync(job, cancellationToken);
                await serviceBusService.PublicarEventoProgresoAsync(
                    job.Id, job.Estado.ToString(), job.Progreso, job.TotalFilas, job.FilasExitosas, job.FilasConErrores, job.Mensaje, cancellationToken);

                // Procesar filas válidas creando usuarios
                int usuariosCreados = 0;
                int procesadas = 0;

                foreach (var fila in filasValidadas)
                {
                    try
                    {
                        // Mapear fila a CrearUsuarioSolicitud
                        var crearUsuarioRequest = await mapperService.MapearFilaAUsuarioAsync(fila, job.IdCompania, cancellationToken);
                        
                        if (crearUsuarioRequest == null)
                        {
                            _logger.LogWarning("No se pudo mapear la fila {Fila} a CrearUsuarioSolicitud", fila.NumeroFila);
                            job.FilasConErrores++;
                            continue;
                        }

                        // Crear usuario usando el caso de uso existente
                        await crearUsuarioCasoDeUso.EjecutarAsync(crearUsuarioRequest, cancellationToken);
                        usuariosCreados++;

                        procesadas++;
                        var progreso = 50 + (int)((procesadas / (double)filasValidadas.Count) * 40);
                        job.Progreso = progreso;
                        job.FilasExitosas = usuariosCreados;

                        // Publicar progreso cada 10 filas o al final
                        if (procesadas % 10 == 0 || procesadas == filasValidadas.Count)
                        {
                            await jobRepositorio.ActualizarAsync(job, cancellationToken);
                            await serviceBusService.PublicarEventoProgresoAsync(
                                job.Id, job.Estado.ToString(), job.Progreso, job.TotalFilas, job.FilasExitosas, job.FilasConErrores, 
                                $"Procesadas {procesadas} de {filasValidadas.Count} filas", cancellationToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error al procesar fila {Fila}: {Error}", fila.NumeroFila, ex.Message);
                        job.FilasConErrores++;
                        job.FilasExitosas--;
                    }
                }

                job.FilasExitosas = usuariosCreados;
            }

            // Paso 5: Completar job
            job.Progreso = 100;
            job.Estado = EstadoBulkLoadJob.Completado;
            job.FechaFinalizacion = DateTime.UtcNow;
            job.Mensaje = $"Proceso completado. Exitosas: {job.FilasExitosas}, Con errores: {job.FilasConErrores}";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            await serviceBusService.PublicarEventoCompletadoAsync(
                job.Id, job.TotalFilas, job.FilasExitosas, job.FilasConErrores, cancellationToken);

            _logger.LogInformation("Job completado: {JobId}, Exitosas: {Exitosas}, Errores: {Errores}", 
                job.Id, job.FilasExitosas, job.FilasConErrores);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar job: {JobId}", job.Id);
            
            job.Estado = EstadoBulkLoadJob.Fallido;
            job.FechaFinalizacion = DateTime.UtcNow;
            job.Mensaje = $"Error: {ex.Message}";
            await jobRepositorio.ActualizarAsync(job, cancellationToken);
            
            await serviceBusService.PublicarEventoFallidoAsync(
                job.Id, ex.Message, null, cancellationToken);
            
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor != null)
        {
            await _processor.StopProcessingAsync(cancellationToken);
        }
        await base.StopAsync(cancellationToken);
    }
}

