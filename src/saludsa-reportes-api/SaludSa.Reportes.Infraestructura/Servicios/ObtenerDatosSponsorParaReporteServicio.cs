using System.Net.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Clientes;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Obtiene nombre y logo del sponsor para el reporte Excel.
/// Si sponsorId es un GUID (idCompania/IdTenant), usa gRPC y descarga la imagen desde la URL del blob (LogoUrl).
/// En caso contrario usa las tablas locales y la ruta de archivos configurada.
/// </summary>
public class ObtenerDatosSponsorParaReporteServicio : IObtenerDatosSponsorParaReporteServicio
{
    /// <summary>URL por defecto del logo cuando la compañía no tiene LogoUrl (configurable en Exportacion:LogoUrlPorDefecto).</summary>
    private const string LogoUrlPorDefecto = "https://stblobnexsadev.blob.core.windows.net/imagenes/ImagenesCertificados/3_3_3.png";

    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly INombreSponsorServicio _nombreSponsorServicio;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ObtenerDatosSponsorParaReporteServicio> _logger;

    /// <summary>
    /// Inicializa el servicio con las dependencias necesarias.
    /// </summary>
    public ObtenerDatosSponsorParaReporteServicio(
        IUsuariosGrpcClient usuariosGrpcClient,
        INombreSponsorServicio nombreSponsorServicio,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<ObtenerDatosSponsorParaReporteServicio> logger)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _nombreSponsorServicio = nombreSponsorServicio ?? throw new ArgumentNullException(nameof(nombreSponsorServicio));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<(string? NombreCompania, byte[]? LogoBytes)> ObtenerNombreYLogoAsync(string? sponsorId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sponsorId))
        {
            return (null, null);
        }

        var id = sponsorId.Trim();

        // Cuando es GUID (idCompania/IdTenant), obtener nombre y LogoUrl por gRPC y descargar imagen desde la URL del blob
        if (Guid.TryParse(id, out var idCompania))
        {
            try
            {
                var (_, encontrado, nombreCompania, logoUrl) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken);

                if (!encontrado)
                {
                    return (null, null);
                }

                // Usar LogoUrl de la compañía o URL por defecto si no tiene
                var urlLogo = !string.IsNullOrWhiteSpace(logoUrl)
                    ? logoUrl
                    : (_configuration["Exportacion:LogoUrlPorDefecto"] ?? LogoUrlPorDefecto);

                byte[]? logoBytes = null;
                if (!string.IsNullOrWhiteSpace(urlLogo))
                {
                    logoBytes = await DescargarImagenDesdeUrlAsync(urlLogo, cancellationToken);
                    if (logoBytes == null)
                    {
                        _logger.LogWarning("No se pudo descargar la imagen del logo desde la URL para SponsorId: {SponsorId}", id);
                    }
                }

                return (nombreCompania, logoBytes);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al obtener datos del sponsor por gRPC para SponsorId: {SponsorId}", id);
                return (null, null);
            }
        }

        // Fallback: nombre desde tablas locales y logo desde ruta de archivos
        var nombre = await _nombreSponsorServicio.ObtenerNombrePorIdAsync(id, cancellationToken);
        var logoBytesArchivo = await ObtenerLogoDesdeArchivoAsync(id, cancellationToken);
        return (nombre, logoBytesArchivo);
    }

    /// <summary>
    /// Descarga la imagen desde la URL del blob.
    /// </summary>
    private async Task<byte[]?> DescargarImagenDesdeUrlAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            var bytes = await client.GetByteArrayAsync(new Uri(url), cancellationToken);
            return bytes;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al descargar imagen desde URL: {Url}", url);
            return null;
        }
    }

    /// <summary>
    /// Obtiene el logo desde la ruta de archivos configurada (fallback cuando sponsorId no es GUID).
    /// </summary>
    private async Task<byte[]?> ObtenerLogoDesdeArchivoAsync(string sponsorId, CancellationToken cancellationToken)
    {
        var logoPath = _configuration["Exportacion:LogoPath"];
        if (string.IsNullOrEmpty(logoPath))
        {
            return null;
        }

        var rutaCompleta = Path.Combine(logoPath, $"{sponsorId}.png");
        if (!File.Exists(rutaCompleta))
        {
            return null;
        }

        return await File.ReadAllBytesAsync(rutaCompleta, cancellationToken);
    }
}
