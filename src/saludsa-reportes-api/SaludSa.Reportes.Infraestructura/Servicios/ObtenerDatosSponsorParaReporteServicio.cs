using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Clientes;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Obtiene nombre y logo del sponsor para el reporte Excel.
/// Obtiene la URL del logo desde la base de datos mediante gRPC cuando el sponsorId es GUID.
/// Si el sponsorId es numérico, solo obtiene el nombre desde tablas locales (igual que en consulta).
/// Obtiene imágenes desde Blob Storage exclusivamente vía gRPC. Si falla el gRPC, se propaga el error.
/// </summary>
public class ObtenerDatosSponsorParaReporteServicio : IObtenerDatosSponsorParaReporteServicio
{
    private static readonly (string? NombreCompania, byte[]? LogoBytes) ResultadoVacio = (null, null);
    private static readonly byte[]? LogoBytesNull = null;

    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly IBlobStorageGrpcClient _blobStorageGrpcClient;
    private readonly INombreSponsorServicio _nombreSponsorServicio;
    private readonly ILogger<ObtenerDatosSponsorParaReporteServicio> _logger;

    /// <summary>
    /// Inicializa el servicio con las dependencias necesarias.
    /// </summary>
    public ObtenerDatosSponsorParaReporteServicio(
        IUsuariosGrpcClient usuariosGrpcClient,
        IBlobStorageGrpcClient blobStorageGrpcClient,
        INombreSponsorServicio nombreSponsorServicio,
        ILogger<ObtenerDatosSponsorParaReporteServicio> logger)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _blobStorageGrpcClient = blobStorageGrpcClient ?? throw new ArgumentNullException(nameof(blobStorageGrpcClient));
        _nombreSponsorServicio = nombreSponsorServicio ?? throw new ArgumentNullException(nameof(nombreSponsorServicio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<(string? NombreCompania, byte[]? LogoBytes)> ObtenerNombreYLogoAsync(string? sponsorId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sponsorId))
        {
            return ResultadoVacio;
        }

        var id = sponsorId.Trim();

        if (Guid.TryParse(id, out var idCompania))
        {
            return await ObtenerDatosPorGuidAsync(idCompania, id, cancellationToken);
        }

        return await ObtenerDatosPorIdNumericoAsync(id, cancellationToken);
    }

    private async Task<(string? NombreCompania, byte[]? LogoBytes)> ObtenerDatosPorGuidAsync(Guid idCompania, string id, CancellationToken cancellationToken)
    {
        try
        {
            var (_, encontrado, nombreCompania, logoUrl) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken);

            if (!encontrado)
            {
                return ResultadoVacio;
            }

            if (string.IsNullOrWhiteSpace(logoUrl))
            {
                return (nombreCompania, LogoBytesNull);
            }

            var logoBytes = await ObtenerImagenDesdeBlobStorageAsync(logoUrl, cancellationToken);
            ValidarLogoBytes(logoBytes, id, logoUrl);

            return (nombreCompania, logoBytes);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener datos del sponsor por gRPC para SponsorId: {SponsorId}", id);
            }
            return ResultadoVacio;
        }
    }

    private async Task<(string? NombreCompania, byte[]? LogoBytes)> ObtenerDatosPorIdNumericoAsync(string id, CancellationToken cancellationToken)
    {
        var nombre = await _nombreSponsorServicio.ObtenerNombrePorIdAsync(id, cancellationToken);
        
        if (!int.TryParse(id, out var idAffinity))
        {
            return (nombre, LogoBytesNull);
        }

        try
        {
            var (encontrado, nombreDesdeGrpc, logoUrl) = await _usuariosGrpcClient.ObtenerLogoUrlPorIdAffinityAsync(idAffinity, cancellationToken);

            if (!string.IsNullOrWhiteSpace(nombreDesdeGrpc))
            {
                nombre = nombreDesdeGrpc;
            }

            if (!encontrado || string.IsNullOrWhiteSpace(logoUrl))
            {
                return (nombre, LogoBytesNull);
            }

            var logoBytes = await ObtenerImagenDesdeBlobStorageAsync(logoUrl, cancellationToken);
            ValidarLogoBytes(logoBytes, id, logoUrl);

            return (nombre, logoBytes);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener LogoUrl o imagen por IdAffinity para SponsorId: {SponsorId}", id);
            }
            throw;
        }
    }

    private static void ValidarLogoBytes(byte[]? logoBytes, string sponsorId, string logoUrl)
    {
        if (logoBytes == null || logoBytes.Length == 0)
        {
            throw new InvalidOperationException($"No se pudo obtener la imagen desde Blob Storage vía gRPC para SponsorId: {sponsorId}, LogoUrl: {logoUrl}");
        }
    }

    /// <summary>
    /// Obtiene la imagen desde Blob Storage usando gRPC.
    /// Extrae el contenedor y nombre del blob desde la URL de Azure Blob Storage.
    /// Si falla el gRPC, se propaga la excepción para que se pueda solucionar el problema.
    /// </summary>
    /// <exception cref="InvalidOperationException">Si la URL no es de Azure Blob Storage o no se puede parsear.</exception>
    /// <exception cref="Exception">Si falla la llamada gRPC o el blob está vacío.</exception>
    private async Task<byte[]?> ObtenerImagenDesdeBlobStorageAsync(string url, CancellationToken cancellationToken)
    {
        var (contenedor, nombreBlob) = ExtraerContenedorYNombreBlob(url);
        
        if (string.IsNullOrWhiteSpace(contenedor) || string.IsNullOrWhiteSpace(nombreBlob))
        {
            throw new InvalidOperationException($"URL no es de Azure Blob Storage o no se pudo parsear: {url}");
        }

        var contenido = await _blobStorageGrpcClient.ObtenerBlobAsync(
            contenedor,
            nombreBlob,
            nombreConexion: null,
            cancellationToken);

        if (contenido == null || contenido.Length == 0)
        {
            throw new InvalidOperationException($"Blob no encontrado o vacío en gRPC: Contenedor={contenedor}, NombreBlob={nombreBlob}");
        }

        return contenido;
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
    private static (string? contenedor, string? nombreBlob) ExtraerContenedorYNombreBlob(string url)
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

            return (containerName, blobName);
        }
        catch (UriFormatException)
        {
            return (null, null);
        }
    }

}
