using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Digitalizacion.Dominio;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Constantes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de Azure Blob Storage para certificados usando SDK directo de Azure
/// </summary>
public class ServicioBlobStorage : IServicioBlobStorage
{
    private const string NombreSecretoConnectionString = "AzureStorage--ConnectionString";
    private const string NombreContenedor = "certificados";
    private const string MensajeIdVentasRequerido =
        "Se requiere IdVentas válido para guardar el certificado bajo la estructura de digitalización en Blob.";
    private const string MensajePrefijoRutaNoResuelto =
        "No se pudo resolver la carpeta de destino de digitalización en Blob para la venta indicada.";
    private const string ExtensionPdf = ".pdf";
    private const string ContentTypePdf = "application/pdf";

    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly IResolverPrefijoRutaCertificadoBlobPuerto _resolverPrefijoRutaCertificadoBlob;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioBlobStorage(
        IServicioKeyVault servicioKeyVault,
        IResolverPrefijoRutaCertificadoBlobPuerto resolverPrefijoRutaCertificadoBlob,
        ILoggerPort loggerEventGrid)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _resolverPrefijoRutaCertificadoBlob = resolverPrefijoRutaCertificadoBlob
            ?? throw new ArgumentNullException(nameof(resolverPrefijoRutaCertificadoBlob));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<string> SubirCertificadoPdfAsync(
        byte[] pdfBytes,
        string nombreArchivo,
        Guid? idVentas = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pdfBytes);
        
        if (string.IsNullOrWhiteSpace(nombreArchivo))
        {
            throw new ArgumentException("El nombre del archivo es requerido", nameof(nombreArchivo));
        }

        try
        {
            // Obtener la cadena de conexión desde Key Vault
            var connectionString = await _servicioKeyVault.ObtenerSecretoAsync(NombreSecretoConnectionString);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener la connection string de Blob Storage desde Key Vault. " +
                    $"Secreto: {NombreSecretoConnectionString}");
            }

            if (!idVentas.HasValue || idVentas.Value == Guid.Empty)
            {
                throw new InvalidOperationException(MensajeIdVentasRequerido);
            }

            var prefijoRuta = await _resolverPrefijoRutaCertificadoBlob.ObtenerPrefijoRutaVirtualDestinoAsync(
                idVentas.Value,
                cancellationToken);
            if (string.IsNullOrWhiteSpace(prefijoRuta))
            {
                throw new InvalidOperationException(MensajePrefijoRutaNoResuelto);
            }

            // Construir la ruta completa del blob
            var nombreBlobCompleto = $"{prefijoRuta}/{LimpiarNombreArchivo(nombreArchivo)}{ExtensionPdf}";

            // Crear cliente de Blob Storage usando SDK directo de Azure
            var blobServiceClient = new BlobServiceClient(connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(NombreContenedor);
            
            // Asegurar que el contenedor existe
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
            
            var blobClient = containerClient.GetBlobClient(nombreBlobCompleto);

            // Subir el archivo con metadatos
            var blobHttpHeaders = new BlobHttpHeaders
            {
                ContentType = ContentTypePdf
            };

            var metadata = new Dictionary<string, string>
            {
                { "nombreArchivo", nombreArchivo },
                { "tipo", "certificado" }
            };

            await blobClient.UploadAsync(
                new BinaryData(pdfBytes),
                new BlobUploadOptions
                {
                    HttpHeaders = blobHttpHeaders,
                    Metadata = metadata
                },
                cancellationToken);

            // Retornar la URL del blob
            return blobClient.Uri.ToString();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al subir certificado PDF a Blob Storage",
                ex,
                new Dictionary<string, string>
                {
                    { "NombreArchivo", nombreArchivo },
                    { "TamanioBytes", pdfBytes.Length.ToString() },
                    { "NombreSecreto", NombreSecretoConnectionString }
                });
            throw;
        }
    }

    public async Task<bool> ExisteCertificadoAsync(
        string nombreArchivo,
        Guid? idVentas = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(nombreArchivo))
        {
            return false;
        }

        if (!idVentas.HasValue || idVentas.Value == Guid.Empty)
        {
            return false;
        }

        try
        {
            // Obtener la cadena de conexión desde Key Vault
            var connectionString = await _servicioKeyVault.ObtenerSecretoAsync(NombreSecretoConnectionString);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return false;
            }

            var prefijoRuta = await _resolverPrefijoRutaCertificadoBlob.ObtenerPrefijoRutaVirtualDestinoAsync(
                idVentas.Value,
                cancellationToken);
            if (string.IsNullOrWhiteSpace(prefijoRuta))
            {
                return false;
            }

            var nombreBlobCompleto = $"{prefijoRuta}/{LimpiarNombreArchivo(nombreArchivo)}{ExtensionPdf}";

            // Verificar si el blob existe usando SDK directo de Azure
            var blobServiceClient = new BlobServiceClient(connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(NombreContenedor);
            var blobClient = containerClient.GetBlobClient(nombreBlobCompleto);

            return await blobClient.ExistsAsync(cancellationToken);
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
            // Obtener la cadena de conexión desde Key Vault
            var connectionString = await _servicioKeyVault.ObtenerSecretoAsync(NombreSecretoConnectionString);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return null;
            }

            // Extraer el nombre del blob de la URL
            var nombreBlob = ExtraerNombreBlobDeUrl(urlRepositorio);
            if (string.IsNullOrEmpty(nombreBlob))
            {
                return null;
            }

            // Descargar el contenido usando SDK directo de Azure
            var blobServiceClient = new BlobServiceClient(connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(NombreContenedor);
            var blobClient = containerClient.GetBlobClient(nombreBlob);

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

    /// <inheritdoc />
    public async Task MoverCertificadoDeDestinoAEliminadosSiCorrespondeAsync(
        string? urlCompletaBlob,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(urlCompletaBlob))
        {
            return;
        }

        var rutaBlobOrigen = RutaBlobDigitalizacionCertificado.ExtraerRutaBlobDesdeUrl(urlCompletaBlob);
        if (string.IsNullOrEmpty(rutaBlobOrigen))
        {
            return;
        }

        if (!RutaBlobDigitalizacionCertificado.IntentarResolverMoverHaciaEliminados(
                rutaBlobOrigen,
                out var nombreCarpetaRaiz,
                out _,
                out var rutaRelativaBlob))
        {
            return;
        }

        var rutaBlobDestino =
            $"{nombreCarpetaRaiz}/{EstructuraBlobDigitalizacionConstantes.CARPETA_ELIMINADOS}/{rutaRelativaBlob}";

        try
        {
            var connectionString = await _servicioKeyVault.ObtenerSecretoAsync(NombreSecretoConnectionString);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener la connection string de Blob Storage desde Key Vault. Secreto: {NombreSecretoConnectionString}");
            }

            var blobServiceClient = new BlobServiceClient(connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(NombreContenedor);
            var blobOrigen = containerClient.GetBlobClient(rutaBlobOrigen);
            var blobDestino = containerClient.GetBlobClient(rutaBlobDestino);

            if (!await blobOrigen.ExistsAsync(cancellationToken))
            {
                return;
            }

            if (await blobDestino.ExistsAsync(cancellationToken))
            {
                throw new InvalidOperationException(
                    $"Ya existe un archivo en la ruta de destino '{rutaBlobDestino}'.");
            }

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
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al mover certificado de DESTINO/ACTUALIZADOS a ELIMINADOS en Blob Storage",
                ex,
                new Dictionary<string, string>
                {
                    { "UrlCompletaBlob", urlCompletaBlob },
                    { "RutaOrigen", rutaBlobOrigen },
                    { "RutaDestino", rutaBlobDestino }
                });
            throw new InvalidOperationException(
                $"Error al mover el archivo a la carpeta ELIMINADOS: {ex.Message}",
                ex);
        }
    }

    /// <summary>
    /// Extrae el nombre del blob de una URL completa (ruta relativa al contenedor).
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
