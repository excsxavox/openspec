using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de almacenamiento de archivos
/// Inicialmente almacena en el sistema de archivos local (misma carpeta donde se obtienen las imágenes para PDF)
/// </summary>
public class ServicioAlmacenamientoArchivo : IServicioAlmacenamientoArchivo
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ServicioAlmacenamientoArchivo> _logger;

    public ServicioAlmacenamientoArchivo(
        IConfiguration configuration,
        ILogger<ServicioAlmacenamientoArchivo> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<(bool Exito, string NombreArchivoRepositorio, string RutaArchivo, string? MensajeError)> AlmacenarArchivoAsync(
        Stream archivo,
        string nombreArchivoOriginal,
        Guid idCertificado,
        long idSponsor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener ruta base desde configuración (CDN:BaseUrl o ruta local)
            var rutaBase = ObtenerRutaBase(idSponsor);

            // Crear directorio si no existe
            if (!Directory.Exists(rutaBase))
            {
                Directory.CreateDirectory(rutaBase);
            }

            // Generar nombre único para el archivo en el repositorio
            var extension = Path.GetExtension(nombreArchivoOriginal);
            var nombreArchivoRepositorio = $"certificado_{idCertificado}{extension}";
            var rutaCompleta = Path.Combine(rutaBase, nombreArchivoRepositorio);

            // Guardar archivo
            using (var fileStream = new FileStream(rutaCompleta, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await archivo.CopyToAsync(fileStream, cancellationToken);
                await fileStream.FlushAsync(cancellationToken);
            }

            return (true, nombreArchivoRepositorio, rutaCompleta, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error al almacenar archivo. Nombre original: {NombreOriginal}, IdCertificado: {IdCertificado}",
                nombreArchivoOriginal, idCertificado);
            return (false, string.Empty, string.Empty, $"Error al almacenar el archivo: {ex.Message}");
        }
    }

    public string ObtenerRutaBase(long idSponsor)
    {
        // Prioridad 1: Usar CDN:RutaLocal si está configurada (ruta física donde están las imágenes del PDF)
        var cdnRutaLocal = _configuration["CDN:RutaLocal"];
        if (!string.IsNullOrWhiteSpace(cdnRutaLocal))
        {
            // Normalizar la ruta (expandir variables de entorno si es necesario)
            var rutaNormalizada = Environment.ExpandEnvironmentVariables(cdnRutaLocal);
            
            // Si es una ruta relativa, convertirla a absoluta basada en el directorio actual
            if (!Path.IsPathRooted(rutaNormalizada))
            {
                rutaNormalizada = Path.Combine(Directory.GetCurrentDirectory(), rutaNormalizada);
            }
            
            return rutaNormalizada;
        }

        // Prioridad 2: Intentar extraer ruta local desde CDN:BaseUrl si es una ruta de archivo
        var cdnBaseUrl = _configuration["CDN:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(cdnBaseUrl))
        {
            if (Uri.TryCreate(cdnBaseUrl, UriKind.Absolute, out var uri))
            {
                // Si es una ruta de archivo (file://), extraer la ruta local
                if (uri.Scheme == "file")
                {
                    return uri.LocalPath;
                }
                
                // Si es una URL HTTP/HTTPS, no podemos usar la URL directamente como ruta de archivo
                // Continuar al siguiente paso
            }
            
            // Si no es una URI válida pero es una ruta de archivo absoluta, usarla
            if (!Uri.TryCreate(cdnBaseUrl, UriKind.Absolute, out _) && Path.IsPathRooted(cdnBaseUrl))
            {
                return cdnBaseUrl;
            }
        }

        // Prioridad 3: Fallback a Digitalizacion:RutaAlmacenamientoLocal
        var rutaPorDefecto = _configuration["Digitalizacion:RutaAlmacenamientoLocal"];
        if (!string.IsNullOrWhiteSpace(rutaPorDefecto))
        {
            // Si es relativa, convertirla a absoluta
            if (!Path.IsPathRooted(rutaPorDefecto))
            {
                rutaPorDefecto = Path.Combine(Directory.GetCurrentDirectory(), rutaPorDefecto);
            }
            
            return rutaPorDefecto;
        }

        // Prioridad 4: Fallback final - carpeta por defecto en el directorio actual
        var rutaFinal = Path.Combine(Directory.GetCurrentDirectory(), "certificados_firmados");
        return rutaFinal;
    }
}

