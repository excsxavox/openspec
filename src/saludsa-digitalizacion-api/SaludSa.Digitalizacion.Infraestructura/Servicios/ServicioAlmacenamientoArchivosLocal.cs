using System.IO.Compression;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Digitalizacion.Core.Puertos.Salida;

namespace SaludSa.Digitalizacion.Infraestructura.Servicios;

/// <summary>
/// Implementación de almacenamiento de archivos en sistema de archivos local
/// </summary>
public class ServicioAlmacenamientoArchivosLocal : IServicioAlmacenamientoArchivos
{
    private readonly string _rutaBase;
    private readonly ILogger<ServicioAlmacenamientoArchivosLocal> _logger;

    public ServicioAlmacenamientoArchivosLocal(
        IConfiguration configuration,
        ILogger<ServicioAlmacenamientoArchivosLocal> logger)
    {
        _logger = logger;
        _rutaBase = configuration["AlmacenamientoArchivos:RutaBase"] 
            ?? Path.Combine(Directory.GetCurrentDirectory(), "ArchivosDigitalizacion");

        // Crear directorio si no existe
        if (!Directory.Exists(_rutaBase))
        {
            Directory.CreateDirectory(_rutaBase);
        }
    }

    public async Task<string> GuardarArchivoAsync(
        Stream contenido,
        string nombreArchivo,
        string extension,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Crear estructura de carpetas por año/mes
            var ahora = DateTime.UtcNow;
            var carpetaAño = Path.Combine(_rutaBase, ahora.Year.ToString());
            var carpetaMes = Path.Combine(carpetaAño, ahora.Month.ToString("00"));

            if (!Directory.Exists(carpetaMes))
            {
                Directory.CreateDirectory(carpetaMes);
            }

            // Generar nombre único
            var nombreUnico = $"{Guid.NewGuid()}{extension}";
            var rutaCompleta = Path.Combine(carpetaMes, nombreUnico);

            // Guardar archivo
            using (var fileStream = new FileStream(rutaCompleta, FileMode.Create))
            {
                await contenido.CopyToAsync(fileStream, cancellationToken);
            }

            // Retornar ruta relativa desde la base
            var rutaRelativa = Path.Combine(ahora.Year.ToString(), ahora.Month.ToString("00"), nombreUnico)
                .Replace('\\', '/');

            return rutaRelativa;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar archivo: {NombreArchivo}", nombreArchivo);
            throw;
        }
    }

    public async Task<Stream> ObtenerArchivoAsync(
        string rutaArchivo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var rutaCompleta = Path.Combine(_rutaBase, rutaArchivo.Replace('/', Path.DirectorySeparatorChar));

            if (!File.Exists(rutaCompleta))
            {
                throw new FileNotFoundException($"Archivo no encontrado: {rutaArchivo}");
            }

            return new FileStream(rutaCompleta, FileMode.Open, FileAccess.Read, FileShare.Read);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener archivo: {RutaArchivo}", rutaArchivo);
            throw;
        }
    }

    public async Task EliminarArchivoAsync(
        string rutaArchivo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var rutaCompleta = Path.Combine(_rutaBase, rutaArchivo.Replace('/', Path.DirectorySeparatorChar));

            if (File.Exists(rutaCompleta))
            {
                File.Delete(rutaCompleta);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al eliminar archivo: {RutaArchivo}", rutaArchivo);
            // No lanzar excepción para no interrumpir el flujo
        }
    }

    public async Task<Stream> CrearZipAsync(
        List<(string rutaArchivo, string nombreArchivo)> archivos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var memoryStream = new MemoryStream();

            using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var (rutaArchivo, nombreArchivo) in archivos)
                {
                    try
                    {
                        var archivoStream = await ObtenerArchivoAsync(rutaArchivo, cancellationToken);
                        var entry = zipArchive.CreateEntry(nombreArchivo);

                        using (var entryStream = entry.Open())
                        using (archivoStream)
                        {
                            await archivoStream.CopyToAsync(entryStream, cancellationToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error al agregar archivo al ZIP: {RutaArchivo}", rutaArchivo);
                        // Continuar con los demás archivos
                    }
                }
            }

            memoryStream.Position = 0;
            return memoryStream;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear ZIP");
            throw;
        }
    }
}
