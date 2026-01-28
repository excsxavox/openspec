using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging;
using SaludSa.Digitalizacion.Infraestructura.Servicios;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;
using BlobInfoDominio = SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios.BlobInfo;

namespace SaludSa.Digitalizacion.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Blob Storage usando Azure Blob Storage
/// </summary>
public class BlobStorageRepositorio : IBlobStorageRepositorio
{
    private const string LogPropertyContenedor = "Contenedor";
    private const string LogPropertyNombreBlob = "NombreBlob";
    private const string LogTemplateSeparator = "}, Blob: {";
    
    private readonly IBlobStorageConnectionFactory _connectionFactory;
    private readonly ILogger<BlobStorageRepositorio> _logger;

    public BlobStorageRepositorio(
        IBlobStorageConnectionFactory connectionFactory,
        ILogger<BlobStorageRepositorio> logger)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<string> CrearAsync(
        string contenedor,
        string nombreBlob,
        byte[] contenido,
        string? tipoContenido = null,
        Dictionary<string, string>? metadatos = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var blobServiceClient = await _connectionFactory.ObtenerClienteAsync(nombreConexion);
            var containerClient = blobServiceClient.GetBlobContainerClient(contenedor);
            
            // Asegurar que el contenedor existe
            await containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

            var blobClient = containerClient.GetBlobClient(nombreBlob);

            var options = new BlobUploadOptions();
            
            if (!string.IsNullOrWhiteSpace(tipoContenido))
            {
                options.HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = tipoContenido
                };
            }

            if (metadatos != null && metadatos.Count > 0)
            {
                options.Metadata = metadatos;
            }

            using var stream = new MemoryStream(contenido);
            await blobClient.UploadAsync(stream, options, cancellationToken);

            return blobClient.Uri.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error al crear blob. Contenedor: {" + LogPropertyContenedor + LogTemplateSeparator + LogPropertyNombreBlob + "}", 
                contenedor, nombreBlob);
            throw new InvalidOperationException(
                $"Error al crear blob en el contenedor '{contenedor}' con nombre '{nombreBlob}'. Ver excepción interna para más detalles.", 
                ex);
        }
    }

    public async Task<bool> EliminarAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var blobServiceClient = await _connectionFactory.ObtenerClienteAsync(nombreConexion);
            var containerClient = blobServiceClient.GetBlobContainerClient(contenedor);
            var blobClient = containerClient.GetBlobClient(nombreBlob);

            var resultado = await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);
            return resultado.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error al eliminar blob. Contenedor: {" + LogPropertyContenedor + LogTemplateSeparator + LogPropertyNombreBlob + "}", 
                contenedor, nombreBlob);
            throw new InvalidOperationException(
                $"Error al eliminar blob en el contenedor '{contenedor}' con nombre '{nombreBlob}'. Ver excepción interna para más detalles.", 
                ex);
        }
    }

    public async Task<string> ReemplazarAsync(
        string contenedor,
        string nombreBlob,
        byte[] contenido,
        string? tipoContenido = null,
        Dictionary<string, string>? metadatos = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var blobServiceClient = await _connectionFactory.ObtenerClienteAsync(nombreConexion);
            var containerClient = blobServiceClient.GetBlobContainerClient(contenedor);
            var blobClient = containerClient.GetBlobClient(nombreBlob);

            var options = new BlobUploadOptions();

            if (!string.IsNullOrWhiteSpace(tipoContenido))
            {
                options.HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = tipoContenido
                };
            }

            if (metadatos != null && metadatos.Count > 0)
            {
                options.Metadata = metadatos;
            }

            using var stream = new MemoryStream(contenido);
            await blobClient.UploadAsync(stream, options, cancellationToken);

            return blobClient.Uri.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error al reemplazar blob. Contenedor: {" + LogPropertyContenedor + LogTemplateSeparator + LogPropertyNombreBlob + "}", 
                contenedor, nombreBlob);
            throw new InvalidOperationException(
                $"Error al reemplazar blob en el contenedor '{contenedor}' con nombre '{nombreBlob}'. Ver excepción interna para más detalles.", 
                ex);
        }
    }

    public async Task<byte[]?> ObtenerContenidoAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var blobServiceClient = await _connectionFactory.ObtenerClienteAsync(nombreConexion);
            var containerClient = blobServiceClient.GetBlobContainerClient(contenedor);
            var blobClient = containerClient.GetBlobClient(nombreBlob);

            if (!await blobClient.ExistsAsync(cancellationToken))
            {
                return null;
            }

            var response = await blobClient.DownloadContentAsync(cancellationToken);
            return response.Value.Content.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error al obtener contenido del blob. Contenedor: {" + LogPropertyContenedor + LogTemplateSeparator + LogPropertyNombreBlob + "}", 
                contenedor, nombreBlob);
            throw new InvalidOperationException(
                $"Error al obtener contenido del blob en el contenedor '{contenedor}' con nombre '{nombreBlob}'. Ver excepción interna para más detalles.", 
                ex);
        }
    }

    public async Task<BlobInfoDominio?> ObtenerInformacionAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var blobServiceClient = await _connectionFactory.ObtenerClienteAsync(nombreConexion);
            var containerClient = blobServiceClient.GetBlobContainerClient(contenedor);
            var blobClient = containerClient.GetBlobClient(nombreBlob);

            if (!await blobClient.ExistsAsync(cancellationToken))
            {
                return null;
            }

            var propiedades = await blobClient.GetPropertiesAsync(cancellationToken: cancellationToken);

            return new BlobInfoDominio
            {
                Uri = blobClient.Uri.ToString(),
                TipoContenido = propiedades.Value.ContentType ?? string.Empty,
                Tamanio = propiedades.Value.ContentLength,
                FechaModificacion = propiedades.Value.LastModified,
                Metadatos = propiedades.Value.Metadata != null 
                    ? new Dictionary<string, string>(propiedades.Value.Metadata) 
                    : new Dictionary<string, string>()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error al obtener información del blob. Contenedor: {" + LogPropertyContenedor + LogTemplateSeparator + LogPropertyNombreBlob + "}", 
                contenedor, nombreBlob);
            throw new InvalidOperationException(
                $"Error al obtener información del blob en el contenedor '{contenedor}' con nombre '{nombreBlob}'. Ver excepción interna para más detalles.", 
                ex);
        }
    }

    public async Task<bool> ExisteAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var blobServiceClient = await _connectionFactory.ObtenerClienteAsync(nombreConexion);
            var containerClient = blobServiceClient.GetBlobContainerClient(contenedor);
            var blobClient = containerClient.GetBlobClient(nombreBlob);

            return await blobClient.ExistsAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error al verificar existencia del blob. Contenedor: {" + LogPropertyContenedor + LogTemplateSeparator + LogPropertyNombreBlob + "}", 
                contenedor, nombreBlob);
            throw new InvalidOperationException(
                $"Error al verificar existencia del blob en el contenedor '{contenedor}' con nombre '{nombreBlob}'. Ver excepción interna para más detalles.", 
                ex);
        }
    }
}
