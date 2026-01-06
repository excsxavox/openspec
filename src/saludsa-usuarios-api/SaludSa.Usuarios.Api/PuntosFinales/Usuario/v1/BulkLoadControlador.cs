using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Infraestructura.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using System.Security.Claims;

namespace SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

[ApiController]
[Route("api/usuarios/v1/bulk-load")]
[Produces("application/json")]
[Authorize]
public class BulkLoadControlador : ControllerBase
{
    private readonly BulkLoadJobService _bulkLoadJobService;
    private readonly ILogger<BulkLoadControlador> _logger;

    public BulkLoadControlador(
        BulkLoadJobService bulkLoadJobService,
        ILogger<BulkLoadControlador> logger)
    {
        _bulkLoadJobService = bulkLoadJobService ?? throw new ArgumentNullException(nameof(bulkLoadJobService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Crea un nuevo job de carga masiva de usuarios desde un archivo Excel
    /// </summary>
    /// <param name="archivo">Archivo Excel con los datos de usuarios a cargar (hoja 3)</param>
    /// <returns>Información del job creado</returns>
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<CrearBulkLoadJobResponse>> CrearJob(
        [FromForm] IFormFile archivo,
        CancellationToken cancellationToken)
    {
        try
        {
            // Validar que se haya enviado un archivo
            if (archivo == null || archivo.Length == 0)
            {
                return BadRequest(new { error = "Debe enviar un archivo Excel" });
            }

            // Validar extensión del archivo
            var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (extension != ".xlsx" && extension != ".xls")
            {
                return BadRequest(new { error = "El archivo debe ser un Excel (.xlsx o .xls)" });
            }

            // Validar tamaño del archivo (máximo 10MB)
            const long maxSize = 10 * 1024 * 1024; // 10MB
            if (archivo.Length > maxSize)
            {
                return BadRequest(new { error = $"El archivo no puede exceder {maxSize / 1024 / 1024}MB" });
            }

            // Leer archivo en memoria
            byte[] archivoBytes;
            using (var memoryStream = new MemoryStream())
            {
                await archivo.CopyToAsync(memoryStream, cancellationToken);
                archivoBytes = memoryStream.ToArray();
            }

            // Obtener información del usuario autenticado
            var idCompania = User.ObtenerIdCompania();
            if (!idCompania.HasValue)
            {
                return BadRequest(new { error = "No se encontró información de compañía en el token" });
            }

            var usuarioCreacion = User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "sistema";

            // Crear job y subir archivo
            var response = await _bulkLoadJobService.CrearJobConArchivoAsync(
                archivo.FileName,
                archivoBytes,
                idCompania.Value,
                usuarioCreacion,
                cancellationToken);

            _logger.LogInformation("Job de carga masiva creado: {JobId}, Archivo: {Archivo}, Usuario: {Usuario}",
                response.JobId, archivo.FileName, usuarioCreacion);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Error de validación al crear job de carga masiva");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear job de carga masiva");
            return StatusCode(500, new { error = "Error al crear job de carga masiva" });
        }
    }

    /// <summary>
    /// Obtiene el estado de un job de carga masiva
    /// </summary>
    /// <param name="jobId">ID del job</param>
    /// <returns>Estado actual del job</returns>
    [HttpGet("{jobId}")]
    public async Task<ActionResult<EstadoBulkLoadJobResponse>> ObtenerEstado(
        string jobId,
        CancellationToken cancellationToken)
    {
        try
        {
            var estado = await _bulkLoadJobService.ObtenerEstadoAsync(jobId, cancellationToken);
            if (estado == null)
            {
                return NotFound(new { error = $"Job no encontrado: {jobId}" });
            }

            return Ok(estado);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener estado del job: {JobId}", jobId);
            return StatusCode(500, new { error = "Error al obtener estado del job" });
        }
    }
}

