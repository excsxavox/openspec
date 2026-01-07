using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using System.Text.Json;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Servicio para gestionar jobs de carga masiva
/// </summary>
public class BulkLoadJobService
{
    private readonly IBulkLoadJobRepositorio _jobRepositorio;
    private readonly BulkLoadServiceBusService _serviceBusService;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<BulkLoadJobService> _logger;

    public BulkLoadJobService(
        IBulkLoadJobRepositorio jobRepositorio,
        BulkLoadServiceBusService serviceBusService,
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

        _logger.LogInformation("Job de carga masiva creado y encolado: {JobId}, Archivo: {RutaBlob}", jobId, rutaBlob);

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

        _logger.LogInformation("Job de carga masiva creado: {JobId}", jobId);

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

        _logger.LogWarning("Job de carga masiva creado con error: {JobId}, Error: {Error}", jobId, mensajeError);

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
}

