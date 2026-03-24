using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using SaludSa.Digitalizacion.Infraestructura.Servicios;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;
using BlobInfoDominio = SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios.BlobInfo;

namespace SaludSa.Digitalizacion.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Blob Storage usando Azure Blob Storage
/// </summary>
public class BlobStorageRepositorio : IBlobStorageRepositorio
{
    private readonly IBlobStorageConnectionFactory _connectionFactory;

    public BlobStorageRepositorio(
        IBlobStorageConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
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
            throw new InvalidOperationException(
                $"Error al verificar existencia del blob en el contenedor '{contenedor}' con nombre '{nombreBlob}'. Ver excepción interna para más detalles.", 
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<string> MoverEnMismoContenedorAsync(
        string contenedor,
        string nombreBlobOrigen,
        string nombreBlobDestino,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var blobServiceClient = await _connectionFactory.ObtenerClienteAsync(nombreConexion);
            var containerClient = blobServiceClient.GetBlobContainerClient(contenedor);
            var blobOrigen = containerClient.GetBlobClient(nombreBlobOrigen);
            var blobDestino = containerClient.GetBlobClient(nombreBlobDestino);

            var propiedadesOrigen = await blobOrigen.GetPropertiesAsync(cancellationToken: cancellationToken);
            var cabeceras = new BlobHttpHeaders();
            if (!string.IsNullOrWhiteSpace(propiedadesOrigen.Value.ContentType))
            {
                cabeceras.ContentType = propiedadesOrigen.Value.ContentType;
            }

            var opciones = new BlobUploadOptions
            {
                HttpHeaders = cabeceras
            };

            if (propiedadesOrigen.Value.Metadata is { Count: > 0 })
            {
                opciones.Metadata = new Dictionary<string, string>(propiedadesOrigen.Value.Metadata);
            }

            await using var lectura = await blobOrigen.OpenReadAsync(cancellationToken: cancellationToken);
            await blobDestino.UploadAsync(lectura, opciones, cancellationToken);

            await blobOrigen.DeleteIfExistsAsync(cancellationToken: cancellationToken);

            return blobDestino.Uri.ToString();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Error al mover blob en el contenedor '{contenedor}' de '{nombreBlobOrigen}' a '{nombreBlobDestino}'. Ver excepción interna para más detalles.",
                ex);
        }
    }
}
