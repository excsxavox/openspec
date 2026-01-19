using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Servicio para subir y descargar archivos desde Blob Storage
/// </summary>
public interface IBlobStorageService
{
    Task<string> SubirArchivoAsync(string nombreArchivo, byte[] contenido, string? carpeta = null, CancellationToken cancellationToken = default);
    Task<Stream> DescargarArchivoAsync(string rutaBlob, CancellationToken cancellationToken = default);
}

public class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly string _containerName;
    private readonly ILogger<BlobStorageService> _logger;

    public BlobStorageService(
        IConfiguration configuration,
        ILogger<BlobStorageService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        var connectionString = configuration["AzureStorage:ConnectionString"]
            ?? throw new InvalidOperationException("AzureStorage:ConnectionString no está configurado");

        _containerName = configuration["AzureStorage:ContainerName"] ?? "bulk-load-uploads";
        _blobServiceClient = new BlobServiceClient(connectionString);
        
        // Asegurar que el contenedor existe
        InicializarContenedorAsync().GetAwaiter().GetResult();
    }

    private async Task InicializarContenedorAsync()
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Contenedor de Blob Storage verificado/creado: {ContainerName}", _containerName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al inicializar contenedor de Blob Storage: {ContainerName}", _containerName);
            throw new InvalidOperationException($"Error al inicializar contenedor de Blob Storage '{_containerName}'. Ver excepción interna para más detalles.", ex);
        }
    }

    public async Task<string> SubirArchivoAsync(
        string nombreArchivo,
        byte[] contenido,
        string? carpeta = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            
            // Construir la ruta completa con fecha para organización
            var fecha = DateTime.UtcNow.ToString("yyyy/MM/dd");
            var rutaBlob = string.IsNullOrEmpty(carpeta) 
                ? $"{fecha}/{nombreArchivo}" 
                : $"{carpeta.TrimEnd('/')}/{fecha}/{nombreArchivo}";

            var blobClient = containerClient.GetBlobClient(rutaBlob);

            // Subir archivo
            using var stream = new MemoryStream(contenido);
            await blobClient.UploadAsync(stream, overwrite: true, cancellationToken);

            // Establecer ContentType
            var headers = new BlobHttpHeaders
            {
                ContentType = ObtenerContentType(nombreArchivo)
            };
            await blobClient.SetHttpHeadersAsync(headers, cancellationToken: cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Archivo subido a Blob Storage: {RutaBlob}", rutaBlob);
            }

            return rutaBlob;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al subir archivo a Blob Storage: {NombreArchivo}", nombreArchivo);
            throw new InvalidOperationException($"Error al subir archivo '{nombreArchivo}' a Blob Storage en contenedor '{_containerName}'. Ver excepción interna para más detalles.", ex);
        }
    }

    public async Task<Stream> DescargarArchivoAsync(string rutaBlob, CancellationToken cancellationToken = default)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            var blobClient = containerClient.GetBlobClient(rutaBlob);

            if (!await blobClient.ExistsAsync(cancellationToken))
            {
                throw new FileNotFoundException($"El archivo no existe en Blob Storage: {rutaBlob}");
            }

            var memoryStream = new MemoryStream();
            await blobClient.DownloadToAsync(memoryStream, cancellationToken);
            memoryStream.Position = 0;

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Archivo descargado desde Blob Storage: {RutaBlob}", rutaBlob);
            }
            return memoryStream;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al descargar archivo desde Blob Storage: {RutaBlob}", rutaBlob);
            throw new InvalidOperationException($"Error al descargar archivo '{rutaBlob}' desde Blob Storage en contenedor '{_containerName}'. Ver excepción interna para más detalles.", ex);
        }
    }

    private static string ObtenerContentType(string nombreArchivo)
    {
        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        return extension switch
        {
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".xls" => "application/vnd.ms-excel",
            ".csv" => "text/csv",
            _ => "application/octet-stream"
        };
    }
}

