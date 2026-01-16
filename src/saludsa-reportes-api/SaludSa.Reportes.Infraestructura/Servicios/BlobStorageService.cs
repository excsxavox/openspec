using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de Blob Storage usando Azure Storage
/// </summary>
public class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly string _containerName;
    private readonly string _connectionString;
    private readonly ILogger<BlobStorageService> _logger;

    public BlobStorageService(
        IConfiguration configuration,
        ILogger<BlobStorageService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _connectionString = configuration["AzureStorage:ConnectionString"]
            ?? throw new InvalidOperationException("AzureStorage:ConnectionString no está configurado en appsettings.json");

        _containerName = configuration["AzureStorage:ContainerName"] ?? "reportes-exportados";
        _blobServiceClient = new BlobServiceClient(_connectionString);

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

            // Subir archivo de forma simple
            using var stream = new MemoryStream(contenido);
            await blobClient.UploadAsync(stream, overwrite: true, cancellationToken);

            // Establecer ContentType después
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

    public async Task<string> GenerarUrlSasAsync(
        string rutaBlob,
        int minutosExpiracion = 30,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            var blobClient = containerClient.GetBlobClient(rutaBlob);

            // Verificar que el blob existe
            if (!await blobClient.ExistsAsync(cancellationToken))
            {
                throw new FileNotFoundException($"El archivo no existe en Blob Storage: {rutaBlob}");
            }

            // Generar SAS token usando la connection string
            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = _containerName,
                BlobName = rutaBlob,
                Resource = "b", // blob
                ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(minutosExpiracion)
            };

            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            // Extraer cuenta y clave desde la connection string
            var (accountName, accountKey) = ExtraerCredencialesDesdeConnectionString(_connectionString);

            var sasToken = sasBuilder.ToSasQueryParameters(
                new Azure.Storage.StorageSharedKeyCredential(accountName, accountKey))
                .ToString();

            var urlSas = $"{blobClient.Uri}?{sasToken}";

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("URL SAS generada para: {RutaBlob}, Expira en {Minutos} minutos", 
                    rutaBlob, minutosExpiracion);
            }

            return urlSas;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar URL SAS para: {RutaBlob}", rutaBlob);
            throw new InvalidOperationException($"Error al generar URL SAS para '{rutaBlob}' en contenedor '{_containerName}'. Ver excepción interna para más detalles.", ex);
        }
    }

    private static (string accountName, string accountKey) ExtraerCredencialesDesdeConnectionString(string connectionString)
    {
        // La connection string tiene formato: "DefaultEndpointsProtocol=https;AccountName=nombre;AccountKey=clave;EndpointSuffix=..."
        var partes = connectionString.Split(';');
        string? accountName = null;
        string? accountKey = null;

        foreach (var parte in partes)
        {
            var keyValue = parte.Split('=', 2);
            if (keyValue.Length == 2)
            {
                var key = keyValue[0].Trim();
                var value = keyValue[1].Trim();

                if (key.Equals("AccountName", StringComparison.OrdinalIgnoreCase))
                {
                    accountName = value;
                }
                else if (key.Equals("AccountKey", StringComparison.OrdinalIgnoreCase))
                {
                    accountKey = value;
                }
            }
        }

        if (string.IsNullOrEmpty(accountName) || string.IsNullOrEmpty(accountKey))
        {
            throw new InvalidOperationException("No se pudieron extraer AccountName y AccountKey de la connection string");
        }

        return (accountName, accountKey);
    }

    private static string ObtenerContentType(string nombreArchivo)
    {
        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        return extension switch
        {
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".csv" => "text/csv",
            ".zip" => "application/zip",
            ".pdf" => "application/pdf",
            _ => "application/octet-stream"
        };
    }

    public async Task EliminarArchivoAsync(
        string rutaBlob,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            var blobClient = containerClient.GetBlobClient(rutaBlob);

            await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Archivo eliminado de Blob Storage: {RutaBlob}", rutaBlob);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar archivo de Blob Storage: {RutaBlob}", rutaBlob);
            throw new InvalidOperationException($"Error al eliminar archivo '{rutaBlob}' de Blob Storage en contenedor '{_containerName}'. Ver excepción interna para más detalles.", ex);
        }
    }

    public async Task<bool> ExisteArchivoAsync(
        string rutaBlob,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            var blobClient = containerClient.GetBlobClient(rutaBlob);

            return await blobClient.ExistsAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar existencia de archivo: {RutaBlob}", rutaBlob);
            return false;
        }
    }
}