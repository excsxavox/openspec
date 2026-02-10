using Grpc.Core;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Clientes;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Obtiene nombre y logo del sponsor para el reporte Excel.
/// 
/// Flujo:
/// 1. Obtiene la LogoUrl desde la tabla Compania mediante gRPC (usuarios-api):
///    - Si sponsorId es GUID: usa ObtenerIdAffinityPorCompaniaAsync
///    - Si sponsorId es numérico: usa ObtenerLogoUrlPorIdAffinityAsync
/// 2. Extrae contenedor y nombre del blob desde la LogoUrl de Azure Blob Storage
/// 3. Obtiene la imagen desde Azure Blob Storage usando el gRPC de digitalización (digitalizacion-api)
/// 
/// Si falla el gRPC, se propaga el error para que se pueda solucionar el problema.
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
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("No se encontró CompaniaNegocio para SponsorId: {SponsorId}", id);
                }
                return ResultadoVacio;
            }

            if (string.IsNullOrWhiteSpace(logoUrl))
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("LogoUrl está vacío o nulo para SponsorId: {SponsorId}, NombreCompania: {NombreCompania}", id, nombreCompania);
                }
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
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("SponsorId no es numérico válido. SponsorId: {SponsorId}", id);
            }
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
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("No se encontró LogoUrl o CompaniaNegocio para SponsorId: {SponsorId}, Encontrado: {Encontrado}, LogoUrl: {LogoUrl}", 
                        id, encontrado, logoUrl);
                }
                return (nombre, LogoBytesNull);
            }

            var logoBytes = await ObtenerLogoConManejoErroresAsync(logoUrl, id, cancellationToken);
            return (nombre, logoBytes ?? LogoBytesNull);
        }
        catch (Grpc.Core.RpcException rpcEx)
        {
            return ManejarErrorRpcUsuarios(rpcEx, id, nombre);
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

    private async Task<byte[]?> ObtenerLogoConManejoErroresAsync(string logoUrl, string id, CancellationToken cancellationToken)
    {
        try
        {
            var logoBytes = await ObtenerImagenDesdeBlobStorageAsync(logoUrl, cancellationToken);
            
            if (logoBytes == null || logoBytes.Length == 0)
            {
                return null;
            }
            
            ValidarLogoBytes(logoBytes, id, logoUrl);
            return logoBytes;
        }
        catch (Grpc.Core.RpcException blobRpcEx)
        {
            return ManejarErrorRpcBlobStorage(blobRpcEx, id, logoUrl);
        }
        catch (InvalidOperationException invalidOpEx)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(invalidOpEx, 
                    "Error al obtener imagen desde Blob Storage para SponsorId: {SponsorId}, LogoUrl: {LogoUrl}. Se continuará sin logo.", 
                    id, logoUrl);
            }
            return null;
        }
    }

    private byte[]? ManejarErrorRpcBlobStorage(Grpc.Core.RpcException blobRpcEx, string id, string logoUrl)
    {
        if (EsErrorDeConectividadBlobStorage(blobRpcEx))
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(blobRpcEx, 
                    "Servicio gRPC de Blob Storage no disponible o error de protocolo al obtener imagen para SponsorId: {SponsorId}, LogoUrl: {LogoUrl}. Se continuará sin logo.", 
                    id, logoUrl);
            }
            return null;
        }
        
        if (_logger.IsEnabled(LogLevel.Error))
        {
            _logger.LogError(blobRpcEx, "Error gRPC al obtener imagen desde Blob Storage para SponsorId: {SponsorId}, LogoUrl: {LogoUrl}", id, logoUrl);
        }
        throw blobRpcEx;
    }

    private (string? NombreCompania, byte[]? LogoBytes) ManejarErrorRpcUsuarios(Grpc.Core.RpcException rpcEx, string id, string? nombre)
    {
        if (EsErrorDeConectividadUsuarios(rpcEx))
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(rpcEx, 
                    "Servicio gRPC de usuarios no disponible o error de protocolo al obtener LogoUrl por IdAffinity para SponsorId: {SponsorId}. Se continuará sin logo.", 
                    id);
            }
            return (nombre, LogoBytesNull);
        }
        
        if (_logger.IsEnabled(LogLevel.Error))
        {
            _logger.LogError(rpcEx, "Error gRPC al obtener LogoUrl por IdAffinity para SponsorId: {SponsorId}", id);
        }
        throw rpcEx;
    }

    private static bool EsErrorDeConectividadBlobStorage(Grpc.Core.RpcException rpcEx)
    {
        return rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || 
               rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded ||
               (rpcEx.StatusCode == Grpc.Core.StatusCode.Internal && 
                EsErrorDeProtocoloHttp(rpcEx.Status.Detail));
    }

    private static bool EsErrorDeConectividadUsuarios(Grpc.Core.RpcException rpcEx)
    {
        return rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || 
               rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded ||
               (rpcEx.StatusCode == Grpc.Core.StatusCode.Internal && 
                EsErrorDeProtocoloHttp(rpcEx.Status.Detail));
    }

    private static bool EsErrorDeProtocoloHttp(string? detail)
    {
        if (string.IsNullOrWhiteSpace(detail))
        {
            return false;
        }

        return detail.Contains("HTTP_1_1_REQUIRED", StringComparison.OrdinalIgnoreCase) ||
               detail.Contains("HTTP/2", StringComparison.OrdinalIgnoreCase) ||
               detail.Contains("Request protocol", StringComparison.OrdinalIgnoreCase);
    }

    private static void ValidarLogoBytes(byte[]? logoBytes, string sponsorId, string logoUrl)
    {
        if (logoBytes == null || logoBytes.Length == 0)
        {
            throw new InvalidOperationException($"No se pudo obtener la imagen desde Blob Storage vía gRPC para SponsorId: {sponsorId}, LogoUrl: {logoUrl}");
        }
    }

    /// <summary>
    /// Obtiene la imagen desde Azure Blob Storage usando el gRPC de digitalización (digitalizacion-api).
    /// Extrae el contenedor y nombre del blob desde la LogoUrl obtenida de la tabla Compania.
    /// La LogoUrl debe ser una URL válida de Azure Blob Storage (ej: https://{account}.blob.core.windows.net/{container}/{blob-name}).
    /// Si falla el gRPC, se propaga la excepción para que se pueda solucionar el problema.
    /// </summary>
    /// <param name="url">URL de Azure Blob Storage obtenida desde la tabla Compania (campo LogoUrl).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Bytes de la imagen obtenida desde Blob Storage vía gRPC.</returns>
    /// <exception cref="InvalidOperationException">Si la URL no es de Azure Blob Storage o no se puede parsear.</exception>
    /// <exception cref="Exception">Si falla la llamada gRPC al servicio de digitalización o el blob está vacío.</exception>
    private async Task<byte[]?> ObtenerImagenDesdeBlobStorageAsync(string url, CancellationToken cancellationToken)
    {
        var (contenedor, nombreBlob) = ValidarYExtraerContenedorYBlob(url);

        try
        {
            var contenido = await _blobStorageGrpcClient.ObtenerBlobAsync(
                contenedor,
                nombreBlob,
                nombreConexion: null,
                cancellationToken);

            return ValidarYRetornarContenido(contenido, contenedor, nombreBlob, url);
        }
        catch (Grpc.Core.RpcException rpcEx)
        {
            return ManejarErrorRpcBlobNotFound(rpcEx, contenedor, nombreBlob, url);
        }
    }

    private (string contenedor, string nombreBlob) ValidarYExtraerContenedorYBlob(string url)
    {
        var (contenedor, nombreBlob) = ExtraerContenedorYNombreBlob(url);
        
        if (string.IsNullOrWhiteSpace(contenedor) || string.IsNullOrWhiteSpace(nombreBlob))
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError("URL no es de Azure Blob Storage o no se pudo parsear. LogoUrl: {LogoUrl}", url);
            }
            throw new InvalidOperationException($"URL no es de Azure Blob Storage o no se pudo parsear: {url}");
        }

        return (contenedor, nombreBlob);
    }

    private byte[] ValidarYRetornarContenido(byte[]? contenido, string contenedor, string nombreBlob, string url)
    {
        if (contenido == null || contenido.Length == 0)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError("Blob no encontrado o vacío en gRPC. Contenedor: {Contenedor}, NombreBlob: {NombreBlob}", contenedor, nombreBlob);
            }
            throw new InvalidOperationException($"Blob no encontrado o vacío en gRPC: Contenedor={contenedor}, NombreBlob={nombreBlob}");
        }

        return contenido;
    }

    private byte[]? ManejarErrorRpcBlobNotFound(Grpc.Core.RpcException rpcEx, string contenedor, string nombreBlob, string url)
    {
        if (rpcEx.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(rpcEx, 
                    "Blob no encontrado en gRPC. Contenedor: {Contenedor}, NombreBlob: {NombreBlob}, LogoUrl: {LogoUrl}. Se continuará sin logo.", 
                    contenedor, nombreBlob, url);
            }
            return null;
        }
        
        throw rpcEx;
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
            
            // Decodificar el nombre del blob por si tiene caracteres codificados en la URL
            blobName = Uri.UnescapeDataString(blobName);

            return (containerName, blobName);
        }
        catch (UriFormatException)
        {
            return (null, null);
        }
    }

}
