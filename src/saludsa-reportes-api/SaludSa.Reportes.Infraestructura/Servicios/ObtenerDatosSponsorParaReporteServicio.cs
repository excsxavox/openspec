using Grpc.Core;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Servicio que obtiene nombre y logo del sponsor para el reporte Excel.
/// 
/// Flujo:
/// 1. Obtiene la LogoUrl desde la tabla Compania mediante gRPC (usuarios-api):
///    - Si sponsorId es GUID: usa ObtenerIdAffinityPorCompaniaAsync
///    - Si sponsorId es numérico: usa ObtenerLogoUrlPorIdAffinityAsync
/// 2. Extrae contenedor y nombre del blob desde la LogoUrl de Azure Blob Storage
/// 3. Obtiene la imagen desde Azure Blob Storage usando el gRPC de digitalización (digitalizacion-api)
/// 
/// Si falla el gRPC, se continúa sin logo (retorna null) y se registra el error en EventGrid.
/// </summary>
public class ObtenerDatosSponsorParaReporteServicio : IObtenerDatosSponsorParaReporteServicio
{
    private static readonly (string? NombreCompania, byte[]? LogoBytes) ResultadoVacio = (null, null);
    private static readonly byte[]? LogoBytesNull = null;

    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly IBlobStorageGrpcClient _blobStorageGrpcClient;
    private readonly INombreSponsorServicio _nombreSponsorServicio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio con las dependencias necesarias
    /// </summary>
    /// <param name="usuariosGrpcClient">Cliente gRPC para obtener datos de usuarios/companias</param>
    /// <param name="blobStorageGrpcClient">Cliente gRPC para obtener blobs de Azure Storage</param>
    /// <param name="nombreSponsorServicio">Servicio para obtener nombre del sponsor</param>
    /// <param name="loggerEventGrid">Logger para EventGrid para registrar excepciones</param>
    public ObtenerDatosSponsorParaReporteServicio(
        IUsuariosGrpcClient usuariosGrpcClient,
        IBlobStorageGrpcClient blobStorageGrpcClient,
        INombreSponsorServicio nombreSponsorServicio,
        ILoggerPort loggerEventGrid)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _blobStorageGrpcClient = blobStorageGrpcClient ?? throw new ArgumentNullException(nameof(blobStorageGrpcClient));
        _nombreSponsorServicio = nombreSponsorServicio ?? throw new ArgumentNullException(nameof(nombreSponsorServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene el nombre y logo del sponsor para incluir en el reporte Excel
    /// </summary>
    /// <param name="sponsorId">Identificador del sponsor (puede ser GUID o numérico)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con el nombre de la compañia y los bytes del logo, o (null, null) si no se encuentra o falla</returns>
    public async Task<(string? NombreCompania, byte[]? LogoBytes)> ObtenerNombreYLogoAsync(string? sponsorId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sponsorId))
        {
            return ResultadoVacio;
        }

        var id = sponsorId.Trim();

        if (Guid.TryParse(id, out var idCompania))
        {
            return await ObtenerDatosPorGuidAsync(idCompania, cancellationToken);
        }

        return await ObtenerDatosPorIdNumericoAsync(id, cancellationToken);
    }

    /// <summary>
    /// Obtiene los datos del sponsor cuando el identificador es un GUID
    /// </summary>
    /// <param name="idCompania">Identificador GUID de la compañia</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con el nombre de la compañia y los bytes del logo, o (null, null) si no se encuentra o falla</returns>
    private async Task<(string? NombreCompania, byte[]? LogoBytes)> ObtenerDatosPorGuidAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        try
        {
            var (_, encontrado, nombreCompania, logoUrl, _, _) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken);

            if (!encontrado)
            {
                return ResultadoVacio;
            }

            if (string.IsNullOrWhiteSpace(logoUrl))
            {
                return (nombreCompania, LogoBytesNull);
            }

            var logoBytes = await ObtenerImagenDesdeBlobStorageAsync(logoUrl, cancellationToken);
            if (logoBytes == null || logoBytes.Length == 0)
            {
                return (nombreCompania, LogoBytesNull);
            }

            return (nombreCompania, logoBytes);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al obtener datos del sponsor por GUID {idCompania}", ex);
            return ResultadoVacio;
        }
    }

    /// <summary>
    /// Obtiene los datos del sponsor cuando el identificador es numérico
    /// </summary>
    /// <param name="id">Identificador numérico del sponsor</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con el nombre de la compañia y los bytes del logo, o (null, null) si no se encuentra o falla</returns>
    private async Task<(string? NombreCompania, byte[]? LogoBytes)> ObtenerDatosPorIdNumericoAsync(string id, CancellationToken cancellationToken)
    {
        var nombre = await _nombreSponsorServicio.ObtenerNombrePorIdAsync(id, cancellationToken);
        
        if (!int.TryParse(id, out var idAffinity))
        {
            return (nombre, LogoBytesNull);
        }

        try
        {
            var (encontrado, nombreDesdeGrpc, logoUrl, _) = await _usuariosGrpcClient.ObtenerLogoUrlPorIdAffinityAsync(idAffinity, cancellationToken);

            if (!string.IsNullOrWhiteSpace(nombreDesdeGrpc))
            {
                nombre = nombreDesdeGrpc;
            }

            if (!encontrado || string.IsNullOrWhiteSpace(logoUrl))
            {
                return (nombre, LogoBytesNull);
            }

            var logoBytes = await ObtenerLogoConManejoErroresAsync(logoUrl, cancellationToken);
            return (nombre, logoBytes);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al obtener datos del sponsor por ID numérico {id}", ex);
            return (nombre, LogoBytesNull);
        }
    }

    /// <summary>
    /// Obtiene el logo del sponsor con manejo de errores
    /// </summary>
    /// <param name="logoUrl">URL del logo en Azure Blob Storage</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Bytes del logo o null si falla o no existe</returns>
    private async Task<byte[]?> ObtenerLogoConManejoErroresAsync(string logoUrl, CancellationToken cancellationToken)
    {
        try
        {
            var logoBytes = await ObtenerImagenDesdeBlobStorageAsync(logoUrl, cancellationToken);

            if (logoBytes == null || logoBytes.Length == 0)
            {
                return null;
            }

            return logoBytes;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al obtener logo del sponsor desde URL {logoUrl}", ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene la imagen desde Azure Blob Storage usando el gRPC de digitalización (digitalizacion-api).
    /// Extrae el contenedor y nombre del blob desde la LogoUrl obtenida de la tabla Compania.
    /// La LogoUrl debe ser una URL válida de Azure Blob Storage (ej: https://{account}.blob.core.windows.net/{container}/{blob-name}).
    /// Si falla el gRPC o la URL es inválida, retorna null y se continúa sin logo.
    /// </summary>
    /// <param name="url">URL de Azure Blob Storage obtenida desde la tabla Compania (campo LogoUrl).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Bytes de la imagen obtenida desde Blob Storage vía gRPC, o null si falla o no existe.</returns>
    private async Task<byte[]?> ObtenerImagenDesdeBlobStorageAsync(string url, CancellationToken cancellationToken)
    {
        var (contenedor, nombreBlob) = ExtraerContenedorYNombreBlob(url);
        if (string.IsNullOrWhiteSpace(contenedor) || string.IsNullOrWhiteSpace(nombreBlob))
        {
            return null;
        }

        try
        {
            var contenido = await _blobStorageGrpcClient.ObtenerBlobAsync(
                contenedor,
                nombreBlob,
                nombreConexion: null,
                cancellationToken);

            if (contenido == null || contenido.Length == 0)
            {
                return null;
            }

            return contenido;
        }
        catch (Grpc.Core.RpcException ex)
        {
            _loggerEventGrid.Error($"Error gRPC al obtener blob desde Azure Storage. Contenedor: {contenedor}, Blob: {nombreBlob}, StatusCode: {ex.StatusCode}", ex);
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error inesperado al obtener blob desde Azure Storage. Contenedor: {contenedor}, Blob: {nombreBlob}", ex);
            return null;
        }
    }

    /// <summary>
    /// Extrae el contenedor y nombre del blob desde una URL de Azure Blob Storage.
    /// Usa el mismo método que ServicioImagenes en ventas-api para mantener consistencia.
    /// Soporta URLs con formato:
    /// - https://{account}.blob.core.windows.net/{container}/{blob-name}
    /// - https://{account}.blob.core.windows.net/{container}/{blob-name}?{sas-token}
    /// Ejemplo: https://stblobnexsadev01.blob.core.windows.net/imagenes/ImagenesCertificados/1_1_1.png
    ///   segments[0] = "/"
    ///   segments[1] = "imagenes/"
    ///   segments[2+] = "ImagenesCertificados/1_1_1.png"
    /// </summary>
    /// <param name="url">URL de Azure Blob Storage de la cual extraer el contenedor y nombre del blob</param>
    /// <returns>Tupla con el nombre del contenedor y el nombre del blob, o (null, null) si la URL es inválida</returns>
    private (string? contenedor, string? nombreBlob) ExtraerContenedorYNombreBlob(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return (null, null);

        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return (null, null);
            }

            // Verificar que sea una URL de Azure Blob Storage
            if (!uri.Host.Contains(".blob.core.windows.net", StringComparison.OrdinalIgnoreCase))
            {
                return (null, null);
            }

            var segments = uri.Segments;
            
            if (segments.Length < 3)
            {
                return (null, null);
            }

            // Extraer contenedor y nombre del blob de la URL (mismo método que ServicioImagenes en ventas-api)
            // segments[0] = "/"
            // segments[1] = "{container}/"
            // segments[2+] = "{blob-path}"
            var containerName = segments[1].TrimEnd('/');
            var blobName = string.Join("", segments.Skip(2)).TrimStart('/');
            
            // Decodificar el nombre del blob por si tiene caracteres codificados en la URL
            blobName = Uri.UnescapeDataString(blobName);

            return (containerName, blobName);
        }
        catch (UriFormatException ex)
        {
            _loggerEventGrid.Error($"Error al parsear URL de Azure Blob Storage: {url}", ex);
            return (null, null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error inesperado al extraer contenedor y nombre blob de URL: {url}", ex);
            return (null, null);
        }
    }

}
