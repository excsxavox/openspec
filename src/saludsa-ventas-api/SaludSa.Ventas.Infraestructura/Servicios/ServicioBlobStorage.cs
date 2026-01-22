using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de Azure Blob Storage para certificados
/// </summary>
public class ServicioBlobStorage : IServicioBlobStorage
{
    private const string NombreSecretoConnectionString = "AzureStorage--ConnectionString";
    private const string ClaveConfiguracionUrlBase = "BlobStorage:CertificadosUrlBase";
    private const string NombreContenedor = "certificados";
    private const string RutaCertificados = "CERTIFICADOS/DESTINO";
    private const string ExtensionPdf = ".pdf";
    private const string ContentTypePdf = "application/pdf";

    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _loggerEventGrid;
    private string? _connectionStringCache;

    public ServicioBlobStorage(
        IServicioKeyVault servicioKeyVault,
        IConfiguration configuration,
        ILoggerPort loggerEventGrid)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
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
            var connectionString = await ObtenerConnectionStringAsync();
            var blobServiceClient = new BlobServiceClient(connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(NombreContenedor);

            // Asegurar que el contenedor existe
            await containerClient.CreateIfNotExistsAsync(
                PublicAccessType.None, 
                cancellationToken: cancellationToken);

            // Construir la ruta completa del blob
            var nombreBlobCompleto = $"{RutaCertificados}/{LimpiarNombreArchivo(nombreArchivo)}{ExtensionPdf}";
            var blobClient = containerClient.GetBlobClient(nombreBlobCompleto);

            // Subir el archivo
            using var stream = new MemoryStream(pdfBytes);
            var blobHttpHeaders = new BlobHttpHeaders
            {
                ContentType = ContentTypePdf
            };

            await blobClient.UploadAsync(
                stream,
                new BlobUploadOptions { HttpHeaders = blobHttpHeaders },
                cancellationToken);

            // Construir y retornar la URL del blob
            var urlBase = ObtenerUrlBase();
            var urlCompleta = $"{urlBase.TrimEnd('/')}/{nombreBlobCompleto}";

            return urlCompleta;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al subir certificado PDF a Blob Storage",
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
            var connectionString = await ObtenerConnectionStringAsync();
            var blobServiceClient = new BlobServiceClient(connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(NombreContenedor);

            var nombreBlobCompleto = $"{RutaCertificados}/{LimpiarNombreArchivo(nombreArchivo)}{ExtensionPdf}";
            var blobClient = containerClient.GetBlobClient(nombreBlobCompleto);

            var exists = await blobClient.ExistsAsync(cancellationToken);
            return exists.Value;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al verificar existencia de certificado en Blob Storage",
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
            var connectionString = await ObtenerConnectionStringAsync();
            var blobServiceClient = new BlobServiceClient(connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(NombreContenedor);

            // Extraer el nombre del blob de la URL
            var nombreBlob = ExtraerNombreBlobDeUrl(urlRepositorio);
            if (string.IsNullOrEmpty(nombreBlob))
            {
                return null;
            }

            var blobClient = containerClient.GetBlobClient(nombreBlob);

            // Verificar si existe
            var exists = await blobClient.ExistsAsync(cancellationToken);
            if (!exists.Value)
            {
                return null;
            }

            // Descargar el contenido
            using var memoryStream = new MemoryStream();
            await blobClient.DownloadToAsync(memoryStream, cancellationToken);
            return memoryStream.ToArray();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al descargar certificado PDF desde Blob Storage",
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

    private async Task<string> ObtenerConnectionStringAsync()
    {
        if (!string.IsNullOrEmpty(_connectionStringCache))
        {
            return _connectionStringCache;
        }

        _connectionStringCache = await _servicioKeyVault.ObtenerSecretoAsync(NombreSecretoConnectionString);
        return _connectionStringCache;
    }

    private string ObtenerUrlBase()
    {
        var urlBase = _configuration[ClaveConfiguracionUrlBase];
        
        if (string.IsNullOrWhiteSpace(urlBase))
        {
            // URL por defecto si no está configurada
            return "https://blnexsadev.blob.core.windows.net/certificados/";
        }

        return urlBase;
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
