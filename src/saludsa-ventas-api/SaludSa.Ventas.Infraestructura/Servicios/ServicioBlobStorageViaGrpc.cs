using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Digitalizacion.Dominio;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Constantes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación de IServicioBlobStorage que sube archivos mediante la API de Digitalización vía gRPC.
/// </summary>
public class ServicioBlobStorageViaGrpc : IServicioBlobStorage
{
    private const string NombreContenedor = "certificados";
    private const string MensajeIdVentasRequerido =
        "Se requiere IdVentas válido para guardar el certificado bajo la estructura de digitalización en Blob.";
    private const string MensajePrefijoRutaNoResuelto =
        "No se pudo resolver la carpeta de destino de digitalización en Blob para la venta indicada.";
    private const string ExtensionPdf = ".pdf";
    private const string ContentTypePdf = "application/pdf";

    private readonly IBlobStorageGrpcClient _blobStorageGrpcClient;
    private readonly IResolverPrefijoRutaCertificadoBlobPuerto _resolverPrefijoRutaCertificadoBlob;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    /// <param name="blobStorageGrpcClient">Cliente gRPC para la API de Digitalización</param>
    /// <param name="resolverPrefijoRutaCertificadoBlob">Resuelve carpeta <c>DESTINO</c> bajo la raíz de digitalización del tenant.</param>
    /// <param name="loggerEventGrid">Logger para registro de eventos</param>
    public ServicioBlobStorageViaGrpc(
        IBlobStorageGrpcClient blobStorageGrpcClient,
        IResolverPrefijoRutaCertificadoBlobPuerto resolverPrefijoRutaCertificadoBlob,
        ILoggerPort loggerEventGrid)
    {
        _blobStorageGrpcClient = blobStorageGrpcClient ?? throw new ArgumentNullException(nameof(blobStorageGrpcClient));
        _resolverPrefijoRutaCertificadoBlob = resolverPrefijoRutaCertificadoBlob
            ?? throw new ArgumentNullException(nameof(resolverPrefijoRutaCertificadoBlob));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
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

            // Usar GUID para evitar conflictos (la API de Digitalización no permite sobrescribir blobs existentes)
            var nombreBase = $"{Guid.NewGuid():N}_{LimpiarNombreArchivo(nombreArchivo)}{ExtensionPdf}";
            var nombreBlobCompleto = $"{prefijoRuta}/{nombreBase}";

            var metadatos = new Dictionary<string, string>
            {
                { "nombreArchivo", nombreArchivo },
                { "tipo", "certificado" }
            };

            var uri = await _blobStorageGrpcClient.CrearBlobAsync(
                NombreContenedor,
                nombreBlobCompleto,
                pdfBytes,
                ContentTypePdf,
                metadatos,
                nombreConexion: null,
                cancellationToken);

            return uri ?? throw new InvalidOperationException("La API de Digitalización no retornó la URI del blob");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al subir certificado PDF a Digitalización API vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "NombreArchivo", nombreArchivo },
                    { "TamanioBytes", pdfBytes.Length.ToString() }
                });
            throw;
        }
    }

    /// <inheritdoc />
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
            var prefijoRuta = await _resolverPrefijoRutaCertificadoBlob.ObtenerPrefijoRutaVirtualDestinoAsync(
                idVentas.Value,
                cancellationToken);
            if (string.IsNullOrWhiteSpace(prefijoRuta))
            {
                return false;
            }

            var nombreBlobCompleto = $"{prefijoRuta}/{LimpiarNombreArchivo(nombreArchivo)}{ExtensionPdf}";
            var contenido = await _blobStorageGrpcClient.ObtenerBlobAsync(
                NombreContenedor,
                nombreBlobCompleto,
                nombreConexion: null,
                cancellationToken);
            return contenido != null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al verificar existencia de certificado en Digitalización API",
                ex,
                new Dictionary<string, string> { { "NombreArchivo", nombreArchivo } });
            return false;
        }
    }

    /// <inheritdoc />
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
            var nombreBlob = ExtraerNombreBlobDeUrl(urlRepositorio);
            if (string.IsNullOrEmpty(nombreBlob))
            {
                return null;
            }

            return await _blobStorageGrpcClient.ObtenerBlobAsync(
                NombreContenedor,
                nombreBlob,
                nombreConexion: null,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al descargar certificado PDF desde Digitalización API",
                ex,
                new Dictionary<string, string> { { "UrlRepositorio", urlRepositorio } });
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

        var rutaBlob = RutaBlobDigitalizacionCertificado.ExtraerRutaBlobDesdeUrl(urlCompletaBlob);
        if (string.IsNullOrEmpty(rutaBlob))
        {
            return;
        }

        if (!RutaBlobDigitalizacionCertificado.IntentarResolverMoverHaciaEliminados(
                rutaBlob,
                out var nombreCarpetaRaiz,
                out var carpetaOrigen,
                out var rutaRelativaBlob))
        {
            return;
        }

        try
        {
            await _blobStorageGrpcClient.MoverBlobDigitalizacionAsync(
                nombreCarpetaRaiz,
                carpetaOrigen,
                EstructuraBlobDigitalizacionConstantes.CARPETA_ELIMINADOS,
                rutaRelativaBlob,
                NombreContenedor,
                nombreConexion: null,
                cancellationToken);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Warning(
                "Blob de certificado no encontrado al mover a ELIMINADOS; se continúa con soft delete del documento",
                new Dictionary<string, string>
                {
                    { "UrlCompletaBlob", urlCompletaBlob },
                    { "RutaBlob", rutaBlob }
                });
        }
        catch (RpcException ex)
        {
            throw new InvalidOperationException(
                ex.Status.Detail ?? ex.Message,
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

        var segments = uri.Segments;
        if (segments.Length < 3)
        {
            return null;
        }

        var blobPath = string.Join("", segments.Skip(2));
        return Uri.UnescapeDataString(blobPath);
    }

    /// <summary>
    /// Limpia el nombre del archivo removiendo caracteres inválidos
    /// </summary>
    private static string LimpiarNombreArchivo(string nombreArchivo)
    {
        var nombreSinExtension = nombreArchivo.EndsWith(ExtensionPdf, StringComparison.OrdinalIgnoreCase)
            ? nombreArchivo[..^ExtensionPdf.Length]
            : nombreArchivo;

        var caracteresInvalidos = new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
        foreach (var caracter in caracteresInvalidos)
        {
            nombreSinExtension = nombreSinExtension.Replace(caracter, '_');
        }

        return nombreSinExtension.Trim();
    }
}
