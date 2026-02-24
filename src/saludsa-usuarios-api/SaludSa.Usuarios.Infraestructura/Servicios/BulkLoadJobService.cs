using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using System.Text.Json;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Servicio para gestionar jobs de carga masiva
/// </summary>
public class BulkLoadJobService : IBulkLoadJobService
{
    private readonly IBulkLoadJobRepositorio _jobRepositorio;
    private readonly IBulkLoadServiceBusService _serviceBusService;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<BulkLoadJobService> _logger;

    public BulkLoadJobService(
        IBulkLoadJobRepositorio jobRepositorio,
        IBulkLoadServiceBusService serviceBusService,
        IBlobStorageService blobStorageService,
        ILogger<BulkLoadJobService> logger)
    {
        _jobRepositorio = jobRepositorio ?? throw new ArgumentNullException(nameof(jobRepositorio));
        _serviceBusService = serviceBusService ?? throw new ArgumentNullException(nameof(serviceBusService));
        _blobStorageService = blobStorageService ?? throw new ArgumentNullException(nameof(blobStorageService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Crea un nuevo job de carga masiva subiendo el archivo Excel y lo encola
    /// Las validaciones de extensión, tamaño, formato Excel e IdCompania se harán en el worker
    /// </summary>
    public async Task<CrearBulkLoadJobResponse> CrearJobConArchivoAsync(
        string nombreArchivo,
        byte[] archivoBytes,
        Guid idCompania,
        string usuarioCreacion,
        CancellationToken cancellationToken = default)
    {
        // Subir archivo a Blob Storage
        // Las validaciones de extensión, tamaño, etc. se harán en el worker
        var rutaBlob = await _blobStorageService.SubirArchivoAsync(
            nombreArchivo, 
            archivoBytes, 
            carpeta: "bulk-load", 
            cancellationToken);

        var jobId = Guid.NewGuid().ToString();

        var job = new BulkLoadJob
        {
            Id = jobId,
            NombreArchivo = nombreArchivo,
            RutaBlob = rutaBlob,
            Estado = EstadoBulkLoadJob.EnCola,
            FechaCreacion = DateTime.UtcNow,
            Progreso = 0,
            IdCompania = idCompania, // Puede ser Guid.Empty, el worker lo validará
            UsuarioCreacion = usuarioCreacion
        };

        await _jobRepositorio.CrearAsync(job, cancellationToken);

        // Encolar job para procesamiento
        await _serviceBusService.EnviarJobParaProcesarAsync(jobId, cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Job de carga masiva creado y encolado: {JobId}, Archivo: {RutaBlob}", jobId, rutaBlob);
        }

        return new CrearBulkLoadJobResponse(
            JobId: jobId,
            Estado: job.Estado,
            FechaCreacion: job.FechaCreacion,
            UrlEstado: $"/api/usuarios/v1/bulk-load/{jobId}"
        );
    }

    /// <summary>
    /// Crea un nuevo job de carga masiva usando una ruta de Blob existente (método legacy)
    /// </summary>
    public async Task<CrearBulkLoadJobResponse> CrearJobAsync(
        CrearBulkLoadJobRequest request,
        Guid idCompania,
        string usuarioCreacion,
        CancellationToken cancellationToken = default)
    {
        var jobId = Guid.NewGuid().ToString();

        var job = new BulkLoadJob
        {
            Id = jobId,
            NombreArchivo = request.NombreArchivo,
            RutaBlob = request.RutaBlob,
            Estado = EstadoBulkLoadJob.EnCola,
            FechaCreacion = DateTime.UtcNow,
            Progreso = 0,
            IdCompania = idCompania,
            UsuarioCreacion = usuarioCreacion
        };

        await _jobRepositorio.CrearAsync(job, cancellationToken);

        // Encolar job para procesamiento
        await _serviceBusService.EnviarJobParaProcesarAsync(jobId, cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Job de carga masiva creado: {JobId}", jobId);
        }

        return new CrearBulkLoadJobResponse(
            JobId: jobId,
            Estado: job.Estado,
            FechaCreacion: job.FechaCreacion,
            UrlEstado: $"/api/usuarios/v1/bulk-load/{jobId}"
        );
    }

    /// <summary>
    /// Crea un job con error (para validaciones que fallan antes de procesar)
    /// </summary>
    public async Task<CrearBulkLoadJobResponse> CrearJobConErrorAsync(
        string mensajeError,
        string? nombreArchivo = null,
        Guid? idCompania = null,
        string usuarioCreacion = "sistema",
        CancellationToken cancellationToken = default)
    {
        var jobId = Guid.NewGuid().ToString();

        var job = new BulkLoadJob
        {
            Id = jobId,
            NombreArchivo = nombreArchivo ?? "sin-archivo",
            RutaBlob = string.Empty,
            Estado = EstadoBulkLoadJob.Fallido,
            FechaCreacion = DateTime.UtcNow,
            FechaFinalizacion = DateTime.UtcNow,
            Progreso = 0,
            Mensaje = mensajeError,
            IdCompania = idCompania ?? Guid.Empty,
            UsuarioCreacion = usuarioCreacion
        };

        await _jobRepositorio.CrearAsync(job, cancellationToken);

        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Job de carga masiva creado con error: {JobId}, Error: {Error}", jobId, mensajeError);
        }

        return new CrearBulkLoadJobResponse(
            JobId: jobId,
            Estado: job.Estado,
            FechaCreacion: job.FechaCreacion,
            UrlEstado: $"/api/usuarios/v1/bulk-load/{jobId}"
        );
    }

    /// <summary>
    /// Obtiene el estado de un job
    /// </summary>
    public async Task<EstadoBulkLoadJobResponse?> ObtenerEstadoAsync(
        string jobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepositorio.ObtenerPorIdAsync(jobId, cancellationToken);
        if (job == null)
        {
            return null;
        }

        List<ErrorValidacionDto>? errores = null;
        if (!string.IsNullOrWhiteSpace(job.ErroresJson))
        {
            try
            {
                errores = JsonSerializer.Deserialize<List<ErrorValidacionDto>>(job.ErroresJson);
            }
            catch
            {
                // Si no se puede deserializar, ignorar
            }
        }

        return new EstadoBulkLoadJobResponse(
            JobId: job.Id,
            Estado: job.Estado,
            FechaCreacion: job.FechaCreacion,
            FechaInicio: job.FechaInicio,
            FechaFinalizacion: job.FechaFinalizacion,
            Progreso: job.Progreso,
            Mensaje: job.Mensaje,
            TotalFilas: job.TotalFilas,
            FilasExitosas: job.FilasExitosas,
            FilasConErrores: job.FilasConErrores,
            Errores: errores
        );
    }

    /// <summary>
    /// Reenvía un job a la cola de procesamiento (útil para jobs que se quedaron atascados en "EnCola")
    /// Permite reenviar jobs en estado "EnCola", "Fallido" o "Procesando" (si está atascado)
    /// </summary>
    public async Task<bool> ReenviarJobAsync(
        string jobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepositorio.ObtenerPorIdAsync(jobId, cancellationToken);
        if (job == null)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("No se puede reenviar job: Job no encontrado: {JobId}", jobId);
            }
            return false;
        }

        // Permitir reenviar jobs en EnCola, Fallido, o Procesando (si está atascado por más de 10 minutos)
        var puedeReenviar = false;
        var razon = "";

        if (job.Estado == EstadoBulkLoadJob.EnCola)
        {
            puedeReenviar = true;
            razon = "está en cola";
        }
        else if (job.Estado == EstadoBulkLoadJob.Fallido)
        {
            puedeReenviar = true;
            razon = "está fallido";
        }
        else if (job.Estado == EstadoBulkLoadJob.Procesando && job.FechaInicio.HasValue)
        {
            // Si está procesando por más de 10 minutos, considerarlo atascado
            var minutosProcesando = (DateTime.UtcNow - job.FechaInicio.Value).TotalMinutes;
            if (minutosProcesando > 10)
            {
                puedeReenviar = true;
                razon = "está procesando desde hace más de 10 minutos (atascado)";
            }
        }

        if (!puedeReenviar)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("No se puede reenviar job: Estado inválido o no atascado. JobId: {JobId}, Estado: {Estado}", jobId, job.Estado);
            }
            return false;
        }

        try
        {
            // Resetear estado a EnCola
            job.Estado = EstadoBulkLoadJob.EnCola;
            job.Progreso = 0;
            job.Mensaje = $"Reenviado manualmente para procesamiento (razón: {razon})";
            job.FechaInicio = null;
            job.FechaFinalizacion = null;
            job.ErroresJson = null;
            await _jobRepositorio.ActualizarAsync(job, cancellationToken);

            // Reenviar a la cola
            await _serviceBusService.EnviarJobParaProcesarAsync(jobId, cancellationToken);
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Job reenviado a la cola: {JobId}, Razón: {Razon}", jobId, razon);
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al reenviar job: {JobId}", jobId);
            return false;
        }
    }

    /// <summary>
    /// Detecta y reintenta jobs que están en "EnCola" por más de X minutos (útil para jobs atascados)
    /// </summary>
    public async Task<int> ReintentarJobsAtascadosAsync(
        int minutosTimeout = 5,
        CancellationToken cancellationToken = default)
    {
        var jobsPendientes = await _jobRepositorio.ObtenerJobsPendientesAsync(cancellationToken);
        var fechaLimite = DateTime.UtcNow.AddMinutes(-minutosTimeout);
        var jobsAtascados = jobsPendientes
            .Where(j => j.Estado == EstadoBulkLoadJob.EnCola && j.FechaCreacion < fechaLimite)
            .ToList();

        int reintentados = 0;
        foreach (var job in jobsAtascados)
        {
            try
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Detectado job atascado en cola: {JobId}, Creado: {FechaCreacion}",
                        job.Id, job.FechaCreacion);
                }

                await _serviceBusService.EnviarJobParaProcesarAsync(job.Id, cancellationToken);
                job.Mensaje = "Reintentado automáticamente después de estar atascado en cola";
                await _jobRepositorio.ActualizarAsync(job, cancellationToken);
                reintentados++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al reintentar job atascado: {JobId}", job.Id);
            }
        }

        if (reintentados > 0 && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Reintentados {Count} jobs atascados en cola", reintentados);
        }

        return reintentados;
    }
}

