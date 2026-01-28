using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de Azure Blob Storage para certificados usando gRPC
/// </summary>
public class ServicioBlobStorage : IServicioBlobStorage
{
    private const string NombreSecretoConnectionString = "AzureStorage--BlobStorage--ConnectionString";
    private const string NombreContenedor = "certificados";
    private const string RutaCertificados = "CERTIFICADOS/DESTINO";
    private const string ExtensionPdf = ".pdf";
    private const string ContentTypePdf = "application/pdf";

    private readonly IBlobStorageGrpcClient _blobStorageGrpcClient;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioBlobStorage(
        IBlobStorageGrpcClient blobStorageGrpcClient,
        IConfiguration configuration,
        ILoggerPort loggerEventGrid)
    {
        _blobStorageGrpcClient = blobStorageGrpcClient ?? throw new ArgumentNullException(nameof(blobStorageGrpcClient));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<string> SubirCertificadoPdfAsync(
        byte[] pdfBytes,
        string nombreArchivo,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pdfBytes);
        
        if (string.IsNullOrWhiteSpace(nombreArchivo))
        {
            throw new ArgumentException("El nombre del archivo es requerido", nameof(nombreArchivo));
        }

        try
        {
            // Construir la ruta completa del blob
            var nombreBlobCompleto = $"{RutaCertificados}/{LimpiarNombreArchivo(nombreArchivo)}{ExtensionPdf}";

            // Subir el archivo usando gRPC
            var uri = await _blobStorageGrpcClient.CrearBlobAsync(
                NombreContenedor,
                nombreBlobCompleto,
                pdfBytes,
                ContentTypePdf,
                metadatos: new Dictionary<string, string>
                {
                    { "nombreArchivo", nombreArchivo },
                    { "tipo", "certificado" }
                },
                nombreConexion: NombreSecretoConnectionString,
                cancellationToken);

            return uri;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al subir certificado PDF a Blob Storage vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "NombreArchivo", nombreArchivo },
                    { "TamanioBytes", pdfBytes.Length.ToString() }
                });
            throw;
        }
    }

    public async Task<bool> ExisteCertificadoAsync(
        string nombreArchivo,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nombreArchivo))
        {
            return false;
        }

        try
        {
            var nombreBlobCompleto = $"{RutaCertificados}/{LimpiarNombreArchivo(nombreArchivo)}{ExtensionPdf}";

            // Intentar obtener el blob para verificar si existe
            var contenido = await _blobStorageGrpcClient.ObtenerBlobAsync(
                NombreContenedor,
                nombreBlobCompleto,
                NombreSecretoConnectionString,
                cancellationToken);

            return contenido != null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al verificar existencia de certificado en Blob Storage vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "NombreArchivo", nombreArchivo }
                });
            return false;
        }
    }

    public async Task<byte[]?> DescargarCertificadoPdfAsync(
        string urlRepositorio,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(urlRepositorio))
        {
            return null;
        }

        try
        {
            // Extraer el nombre del blob de la URL
            var nombreBlob = ExtraerNombreBlobDeUrl(urlRepositorio);
            if (string.IsNullOrEmpty(nombreBlob))
            {
                return null;
            }

            // Descargar el contenido usando gRPC
            var contenido = await _blobStorageGrpcClient.ObtenerBlobAsync(
                NombreContenedor,
                nombreBlob,
                NombreSecretoConnectionString,
                cancellationToken);

            return contenido;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al descargar certificado PDF desde Blob Storage vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "UrlRepositorio", urlRepositorio }
                });
            return null;
        }
    }

    /// <summary>
    /// Extrae el nombre del blob de una URL completa
    /// Ejemplo: https://blnexsadev.blob.core.windows.net/certificados/CERTIFICADOS/DESTINO/CERT-001.pdf
    /// Retorna: CERTIFICADOS/DESTINO/CERT-001.pdf
    /// </summary>
    private static string? ExtraerNombreBlobDeUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return null;
        }

        // Los segmentos incluyen "/" como primer elemento y "/certificados/" como segundo
        // El resto son las partes del path del blob
        var segments = uri.Segments;
        if (segments.Length < 3)
        {
            return null;
        }

        // Saltar el primer segmento ("/") y el contenedor ("certificados/")
        // y unir el resto
        var blobPath = string.Join("", segments.Skip(2));
        return Uri.UnescapeDataString(blobPath);
    }

    /// <summary>
    /// Limpia el nombre del archivo removiendo caracteres inválidos
    /// </summary>
    private static string LimpiarNombreArchivo(string nombreArchivo)
    {
        // Remover extensión si ya viene incluida
        var nombreSinExtension = nombreArchivo.EndsWith(ExtensionPdf, StringComparison.OrdinalIgnoreCase)
            ? nombreArchivo[..^ExtensionPdf.Length]
            : nombreArchivo;

        // Remover caracteres inválidos para nombres de blob
        var caracteresInvalidos = new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
        foreach (var caracter in caracteresInvalidos)
        {
            nombreSinExtension = nombreSinExtension.Replace(caracter, '_');
        }

        return nombreSinExtension.Trim();
    }
}
