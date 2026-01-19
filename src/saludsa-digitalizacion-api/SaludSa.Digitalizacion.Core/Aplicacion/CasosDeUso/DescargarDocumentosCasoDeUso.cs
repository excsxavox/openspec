using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Digitalizacion.Core.Puertos.Salida;

namespace SaludSa.Digitalizacion.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para descargar documentos
/// </summary>
public class DescargarDocumentosCasoDeUso
{
    private readonly IDocumentoDigitalizacionRepositorio _documentoRepositorio;
    private readonly IServicioAlmacenamientoArchivos _almacenamiento;
    private readonly ILogAuditoriaRepositorio _logRepositorio;
    private readonly ILogger<DescargarDocumentosCasoDeUso> _logger;

    public DescargarDocumentosCasoDeUso(
        IDocumentoDigitalizacionRepositorio documentoRepositorio,
        IServicioAlmacenamientoArchivos almacenamiento,
        ILogAuditoriaRepositorio logRepositorio,
        ILogger<DescargarDocumentosCasoDeUso> logger)
    {
        _documentoRepositorio = documentoRepositorio;
        _almacenamiento = almacenamiento;
        _logRepositorio = logRepositorio;
        _logger = logger;
    }

    /// <summary>
    /// Descarga un documento individual
    /// </summary>
    public async Task<Resultado<(Stream contenido, string nombreArchivo, string tipoMime)>> DescargarDocumentoAsync(
        Guid idDocumento,
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var documento = await _documentoRepositorio.ObtenerPorIdAsync(idDocumento, cancellationToken);
            
            if (documento == null || !documento.Activo)
            {
                return Resultado<(Stream contenido, string nombreArchivo, string tipoMime)>.Fallo("Documento no encontrado");
            }

            var contenido = await _almacenamiento.ObtenerArchivoAsync(documento.RutaArchivo, cancellationToken);

            await RegistrarLogAsync(
                idUsuario,
                "DESCARGAR",
                "Descarga de documento",
                "EXITO",
                $"Documento descargado: {documento.NombreArchivo}",
                documento.IdDocumento.ToString(),
                cancellationToken);

            return Resultado<(Stream contenido, string nombreArchivo, string tipoMime)>.Exito(
                (contenido, documento.NombreArchivo, documento.TipoMime));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al descargar documento {IdDocumento}", idDocumento);
            await RegistrarLogAsync(idUsuario, "DESCARGAR", "Descarga de documento", "ERROR", ex.Message, idDocumento.ToString(), cancellationToken);
            return Resultado<(Stream contenido, string nombreArchivo, string tipoMime)>.Fallo("Error al descargar documento");
        }
    }

    /// <summary>
    /// Descarga todos los documentos de un registro como ZIP
    /// </summary>
    public async Task<Resultado<(Stream contenidoZip, string nombreZip)>> DescargarTodosAsync(
        Guid idRegistro,
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var documentos = await _documentoRepositorio.ObtenerPorRegistroAsync(idRegistro, cancellationToken);
            var documentosActivos = documentos.Where(d => d.Activo).ToList();

            if (documentosActivos.Count == 0)
            {
                return Resultado<(Stream contenidoZip, string nombreZip)>.Fallo("No hay documentos para descargar");
            }

            var archivosParaZip = documentosActivos
                .Select(d => (d.RutaArchivo, d.NombreArchivo))
                .ToList();

            var contenidoZip = await _almacenamiento.CrearZipAsync(archivosParaZip, cancellationToken);
            var nombreZip = $"documentos_registro_{idRegistro}_{DateTime.UtcNow:yyyyMMddHHmmss}.zip";

            await RegistrarLogAsync(
                idUsuario,
                "DESCARGAR",
                "Descarga de todos los documentos",
                "EXITO",
                $"Se descargaron {documentosActivos.Count} documento(s) como ZIP",
                idRegistro.ToString(),
                cancellationToken);

            return Resultado<(Stream contenidoZip, string nombreZip)>.Exito((contenidoZip, nombreZip));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al descargar todos los documentos del registro {IdRegistro}", idRegistro);
            await RegistrarLogAsync(idUsuario, "DESCARGAR", "Descarga de todos los documentos", "ERROR", ex.Message, idRegistro.ToString(), cancellationToken);
            return Resultado<(Stream contenidoZip, string nombreZip)>.Fallo("Error al descargar documentos");
        }
    }

    private async Task RegistrarLogAsync(
        Guid idUsuario,
        string accion,
        string seccion,
        string resultado,
        string? mensaje,
        string? datosAfectados,
        CancellationToken cancellationToken)
    {
        try
        {
            var log = new Dominio.Entidades.LogAuditoriaDigitalizacion(
                idUsuario,
                accion,
                seccion,
                resultado,
                mensaje,
                datosAfectados);

            await _logRepositorio.CrearAsync(log, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar log de auditoría");
        }
    }
}
