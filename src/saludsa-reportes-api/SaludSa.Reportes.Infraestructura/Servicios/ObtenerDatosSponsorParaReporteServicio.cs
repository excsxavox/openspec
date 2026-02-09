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
    private const string LogoUrlPorDefecto = "https://stblobnexsadev.blob.core.windows.net/imagenes/ImagenesCertificados/10_10_10.png";

    /// <summary>Ruta por defecto del logo fallback cuando la descarga desde URL falla (configurable en Exportacion:LogoRutaFallback).</summary>
    private const string LogoRutaFallbackPorDefecto = @"C:\Users\edison.cuichan\source\repos\api-nexsa\img\Captura de pantalla 2026-02-09 114947.png";

    /// <summary>PNG mínimo embebido (1x1) para usar cuando no hay archivo en LogoRutaFallback.</summary>
    private static readonly Lazy<byte[]> LogoEmbeddedFallback = new Lazy<byte[]>(() =>
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));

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
        _logger.LogInformation("[Logo] ObtenerNombreYLogoAsync llamado con SponsorId: {SponsorId}", sponsorId ?? "(null)");

        if (string.IsNullOrWhiteSpace(sponsorId))
        {
            _logger.LogInformation("[Logo] SponsorId vacío, retornando (null, null)");
            return (null, null);
        }

        var id = sponsorId.Trim();

        // Cuando es GUID (idCompania/IdTenant), obtener nombre y LogoUrl por gRPC y descargar imagen desde la URL del blob
        if (Guid.TryParse(id, out var idCompania))
        {
            try
            {
                var (_, encontrado, nombreCompania, logoUrl) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken);
                _logger.LogInformation("[Logo] gRPC retornó Encontrado={Encontrado}, NombreCompania={Nombre}, LogoUrl={LogoUrl}",
                    encontrado, nombreCompania ?? "(null)", string.IsNullOrWhiteSpace(logoUrl) ? "(null/vacío)" : "OK");

                // Usar LogoUrl de la compañía o URL por defecto si no tiene (o si la compañía no se encontró por gRPC)
                var urlLogo = !string.IsNullOrWhiteSpace(logoUrl)
                    ? logoUrl
                    : (_configuration["Exportacion:LogoUrlPorDefecto"] ?? LogoUrlPorDefecto);

                _logger.LogInformation("[Logo] URL a descargar: {Url}", urlLogo);

                byte[]? logoBytes = null;
                if (!string.IsNullOrWhiteSpace(urlLogo))
                {
                    logoBytes = await DescargarImagenDesdeUrlAsync(urlLogo, cancellationToken);
                    if (logoBytes == null || logoBytes.Length == 0)
                    {
                        _logger.LogWarning("[Logo] No se pudo descargar la imagen del logo desde la URL para SponsorId: {SponsorId}; usando logo fallback", id);
                        logoBytes = await ObtenerLogoFallbackAsync(cancellationToken);
                    }
                    else
                    {
                        _logger.LogInformation("[Logo] Descarga OK, bytes recibidos: {Length}", logoBytes.Length);
                    }
                }

                // Si gRPC no encontró la compañía (ej. stub o no configurado), al menos devolver logo por defecto para que aparezca en el reporte
                var resultado = (encontrado ? nombreCompania : null, logoBytes);
                _logger.LogInformation("[Logo] Retornando NombreCompania={Nombre}, LogoBytes={BytesLength}",
                    resultado.Item1 ?? "(null)", resultado.Item2?.Length ?? 0);
                return resultado;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Logo] Error al obtener datos del sponsor por gRPC para SponsorId: {SponsorId}", id);
                var urlPorDefecto = _configuration["Exportacion:LogoUrlPorDefecto"] ?? LogoUrlPorDefecto;
                var logoPorDefecto = await DescargarImagenDesdeUrlAsync(urlPorDefecto, cancellationToken);
                if (logoPorDefecto == null || logoPorDefecto.Length == 0)
                {
                    _logger.LogInformation("[Logo] Descarga desde URL falló; usando logo fallback");
                    logoPorDefecto = await ObtenerLogoFallbackAsync(cancellationToken);
                }
                _logger.LogInformation("[Logo] Fallback logo por defecto: {Length} bytes", logoPorDefecto?.Length ?? 0);
                return (null, logoPorDefecto);
            }
        }

        // Fallback: nombre desde tablas locales y logo desde ruta de archivos (o logo por defecto si no hay archivo)
        _logger.LogInformation("[Logo] SponsorId no es GUID, usando tablas locales y archivos. Id={Id}", id);
        var nombre = await _nombreSponsorServicio.ObtenerNombrePorIdAsync(id, cancellationToken);
        var logoBytesArchivo = await ObtenerLogoDesdeArchivoAsync(id, cancellationToken);
        if (logoBytesArchivo != null && logoBytesArchivo.Length > 0)
        {
            _logger.LogInformation("[Logo] Fallback archivo: Nombre={Nombre}, LogoBytes={Length}", nombre ?? "(null)", logoBytesArchivo.Length);
            return (nombre, logoBytesArchivo);
        }
        // No hay archivo de logo para este sponsor: usar logo por defecto desde URL (o embebido si la URL falla)
        _logger.LogInformation("[Logo] Fallback archivo: Nombre={Nombre}, sin archivo de logo; usando logo por defecto desde URL", nombre ?? "(null)");
        var urlLogoDefecto = _configuration["Exportacion:LogoUrlPorDefecto"] ?? LogoUrlPorDefecto;
        var logoBytesDefecto = await DescargarImagenDesdeUrlAsync(urlLogoDefecto, cancellationToken);
        if (logoBytesDefecto == null || logoBytesDefecto.Length == 0)
        {
            _logger.LogInformation("[Logo] Descarga desde URL falló (ej. 409 acceso no público); usando logo fallback desde ruta");
            logoBytesDefecto = await ObtenerLogoFallbackAsync(cancellationToken);
        }
        _logger.LogInformation("[Logo] Logo por defecto: {Length} bytes", logoBytesDefecto?.Length ?? 0);
        return (nombre, logoBytesDefecto);
    }

    /// <summary>
    /// Obtiene el logo de respaldo: primero desde la ruta configurada (Exportacion:LogoRutaFallback), si no desde PNG embebido.
    /// </summary>
    private async Task<byte[]> ObtenerLogoFallbackAsync(CancellationToken cancellationToken)
    {
        var ruta = _configuration["Exportacion:LogoRutaFallback"] ?? LogoRutaFallbackPorDefecto;
        if (!string.IsNullOrWhiteSpace(ruta) && File.Exists(ruta))
        {
            try
            {
                var bytes = await File.ReadAllBytesAsync(ruta, cancellationToken);
                if (bytes.Length > 0)
                {
                    _logger.LogInformation("[Logo] Logo fallback cargado desde archivo: {Ruta}, {Length} bytes", ruta, bytes.Length);
                    return bytes;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Logo] No se pudo leer logo desde ruta fallback: {Ruta}", ruta);
            }
        }
        _logger.LogInformation("[Logo] Usando logo embebido (ruta no configurada o archivo no encontrado)");
        return LogoEmbeddedFallback.Value;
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
            _logger.LogWarning(ex, "[Logo] Error al descargar imagen desde URL: {Url}", url);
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
