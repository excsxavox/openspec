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
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Obteniendo datos del sponsor por GUID. SponsorId: {SponsorId}, IdCompania: {IdCompania}", id, idCompania);
            }

            var (_, encontrado, nombreCompania, logoUrl) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Respuesta gRPC ObtenerIdAffinityPorCompaniaAsync. SponsorId: {SponsorId}, Encontrado: {Encontrado}, NombreCompania: {NombreCompania}, LogoUrl: {LogoUrl}", 
                    id, encontrado, nombreCompania, logoUrl);
            }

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

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Obteniendo imagen desde Blob Storage. SponsorId: {SponsorId}, LogoUrl: {LogoUrl}", id, logoUrl);
            }

            var logoBytes = await ObtenerImagenDesdeBlobStorageAsync(logoUrl, cancellationToken);
            ValidarLogoBytes(logoBytes, id, logoUrl);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Imagen obtenida exitosamente desde Blob Storage. SponsorId: {SponsorId}, TamañoBytes: {TamañoBytes}", id, logoBytes?.Length ?? 0);
            }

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
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Obteniendo datos del sponsor por IdAffinity. SponsorId: {SponsorId}, IdAffinity: {IdAffinity}", id, idAffinity);
            }

            var (encontrado, nombreDesdeGrpc, logoUrl) = await _usuariosGrpcClient.ObtenerLogoUrlPorIdAffinityAsync(idAffinity, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Respuesta gRPC ObtenerLogoUrlPorIdAffinityAsync. SponsorId: {SponsorId}, Encontrado: {Encontrado}, NombreDesdeGrpc: {NombreDesdeGrpc}, LogoUrl: {LogoUrl}", 
                    id, encontrado, nombreDesdeGrpc, logoUrl);
            }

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

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Obteniendo imagen desde Blob Storage. SponsorId: {SponsorId}, LogoUrl: {LogoUrl}", id, logoUrl);
            }

            try
            {
                var logoBytes = await ObtenerImagenDesdeBlobStorageAsync(logoUrl, cancellationToken);
                
                // Si logoBytes es null, significa que el blob no se encontró (ya se logueó el warning)
                if (logoBytes == null || logoBytes.Length == 0)
                {
                    return (nombre, LogoBytesNull);
                }
                
                ValidarLogoBytes(logoBytes, id, logoUrl);

                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Imagen obtenida exitosamente desde Blob Storage. SponsorId: {SponsorId}, TamañoBytes: {TamañoBytes}", id, logoBytes?.Length ?? 0);
                }

                return (nombre, logoBytes);
            }
            catch (Grpc.Core.RpcException blobRpcEx)
            {
                // Si el servicio gRPC de Blob Storage no está disponible o hay problemas de protocolo HTTP/2,
                // retornar solo el nombre sin logo para permitir que el reporte se genere
                var esErrorDeConectividadBlob = blobRpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || 
                                               blobRpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded ||
                                               (blobRpcEx.StatusCode == Grpc.Core.StatusCode.Internal && 
                                                (blobRpcEx.Status.Detail?.Contains("HTTP_1_1_REQUIRED", StringComparison.OrdinalIgnoreCase) == true ||
                                                 blobRpcEx.Status.Detail?.Contains("HTTP/2", StringComparison.OrdinalIgnoreCase) == true ||
                                                 blobRpcEx.Status.Detail?.Contains("Request protocol", StringComparison.OrdinalIgnoreCase) == true));

                if (esErrorDeConectividadBlob)
                {
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        _logger.LogWarning(blobRpcEx, 
                            "Servicio gRPC de Blob Storage no disponible o error de protocolo al obtener imagen para SponsorId: {SponsorId}, LogoUrl: {LogoUrl}. Se continuará sin logo.", 
                            id, logoUrl);
                    }
                    return (nombre, LogoBytesNull);
                }
                
                // Para otros errores gRPC de Blob Storage, propagar la excepción
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError(blobRpcEx, "Error gRPC al obtener imagen desde Blob Storage para SponsorId: {SponsorId}, LogoUrl: {LogoUrl}", id, logoUrl);
                }
                throw;
            }
            catch (InvalidOperationException invalidOpEx)
            {
                // Si hay un error al parsear la URL o validar los bytes, retornar sin logo
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(invalidOpEx, 
                        "Error al obtener imagen desde Blob Storage para SponsorId: {SponsorId}, LogoUrl: {LogoUrl}. Se continuará sin logo.", 
                        id, logoUrl);
                }
                return (nombre, LogoBytesNull);
            }
        }
        catch (Grpc.Core.RpcException rpcEx)
        {
            // Si el servicio gRPC de usuarios no está disponible o hay problemas de protocolo HTTP/2,
            // retornar solo el nombre sin logo para permitir que el reporte se genere
            var esErrorDeConectividad = rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || 
                                       rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded ||
                                       (rpcEx.StatusCode == Grpc.Core.StatusCode.Internal && 
                                        (rpcEx.Status.Detail?.Contains("HTTP_1_1_REQUIRED", StringComparison.OrdinalIgnoreCase) == true ||
                                         rpcEx.Status.Detail?.Contains("HTTP/2", StringComparison.OrdinalIgnoreCase) == true));

            if (esErrorDeConectividad)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(rpcEx, 
                        "Servicio gRPC de usuarios no disponible o error de protocolo al obtener LogoUrl por IdAffinity para SponsorId: {SponsorId}. Se continuará sin logo.", 
                        id);
                }
                return (nombre, LogoBytesNull);
            }
            
            // Para otros errores gRPC, propagar la excepción
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(rpcEx, "Error gRPC al obtener LogoUrl por IdAffinity para SponsorId: {SponsorId}", id);
            }
            throw;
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
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Extrayendo contenedor y nombre del blob desde URL. LogoUrl: {LogoUrl}", url);
        }

        var (contenedor, nombreBlob) = ExtraerContenedorYNombreBlob(url);
        
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Resultado de extracción de URL. LogoUrl: {LogoUrl}, Contenedor: {Contenedor}, NombreBlob: {NombreBlob}", 
                url, contenedor, nombreBlob);
        }
        
        if (string.IsNullOrWhiteSpace(contenedor) || string.IsNullOrWhiteSpace(nombreBlob))
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError("URL no es de Azure Blob Storage o no se pudo parsear. LogoUrl: {LogoUrl}", url);
            }
            throw new InvalidOperationException($"URL no es de Azure Blob Storage o no se pudo parsear: {url}");
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Llamando a gRPC ObtenerBlobAsync. Contenedor: {Contenedor}, NombreBlob: {NombreBlob}", contenedor, nombreBlob);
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
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("Blob no encontrado o vacío en gRPC. Contenedor: {Contenedor}, NombreBlob: {NombreBlob}", contenedor, nombreBlob);
                }
                throw new InvalidOperationException($"Blob no encontrado o vacío en gRPC: Contenedor={contenedor}, NombreBlob={nombreBlob}");
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Blob obtenido exitosamente desde gRPC. Contenedor: {Contenedor}, NombreBlob: {NombreBlob}, TamañoBytes: {TamañoBytes}", 
                    contenedor, nombreBlob, contenido.Length);
            }

            return contenido;
        }
        catch (Grpc.Core.RpcException rpcEx)
        {
            // Si el blob no se encuentra (NotFound), retornar null en lugar de lanzar excepción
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
            
            // Para otros errores gRPC, propagar la excepción
            throw;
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
