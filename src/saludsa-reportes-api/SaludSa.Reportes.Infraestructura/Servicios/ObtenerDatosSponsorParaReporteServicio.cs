using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Clientes;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Obtiene nombre y logo del sponsor para el reporte Excel.
/// Obtiene la URL del logo desde la base de datos mediante gRPC cuando el sponsorId es GUID.
/// Si el sponsorId es numérico, solo obtiene el nombre desde tablas locales (igual que en consulta).
/// </summary>
public class ObtenerDatosSponsorParaReporteServicio : IObtenerDatosSponsorParaReporteServicio
{
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly INombreSponsorServicio _nombreSponsorServicio;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ObtenerDatosSponsorParaReporteServicio> _logger;

    /// <summary>
    /// Inicializa el servicio con las dependencias necesarias.
    /// </summary>
    public ObtenerDatosSponsorParaReporteServicio(
        IUsuariosGrpcClient usuariosGrpcClient,
        INombreSponsorServicio nombreSponsorServicio,
        IHttpClientFactory httpClientFactory,
        ILogger<ObtenerDatosSponsorParaReporteServicio> logger)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _nombreSponsorServicio = nombreSponsorServicio ?? throw new ArgumentNullException(nameof(nombreSponsorServicio));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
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
        byte[]? logoBytes = null;
        string? nombre = null;

        // Si es GUID, obtener nombre y LogoUrl desde la base de datos mediante gRPC
        if (Guid.TryParse(id, out var idCompania))
        {
            try
            {
                var (_, encontrado, nombreCompania, logoUrl) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken);
                _logger.LogInformation("[Logo] gRPC retornó Encontrado={Encontrado}, NombreCompania={Nombre}, LogoUrl={LogoUrl}",
                    encontrado, nombreCompania ?? "(null)", logoUrl ?? "(null)");

                if (!encontrado)
                {
                    _logger.LogWarning("[Logo] Compañía no encontrada para SponsorId: {SponsorId}", id);
                    return (null, null);
                }

                nombre = nombreCompania;

                if (string.IsNullOrWhiteSpace(logoUrl))
                {
                    _logger.LogWarning("[Logo] LogoUrl vacío para SponsorId: {SponsorId}", id);
                    return (nombre, null);
                }

                _logger.LogInformation("[Logo] Descargando imagen desde URL: {Url}", logoUrl);
                logoBytes = await DescargarImagenDesdeUrlAsync(logoUrl, cancellationToken);

                if (logoBytes == null || logoBytes.Length == 0)
                {
                    _logger.LogWarning("[Logo] No se pudo descargar la imagen del logo desde la URL para SponsorId: {SponsorId}", id);
                    return (nombre, null);
                }

                _logger.LogInformation("[Logo] Descarga OK, bytes recibidos: {Length}", logoBytes.Length);
                return (nombre, logoBytes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[Logo] Error al obtener datos del sponsor por gRPC para SponsorId: {SponsorId}", id);
                return (null, null);
            }
        }

        // Si no es GUID (ID numérico), obtener nombre desde tablas locales y LogoUrl desde gRPC por IdAffinity
        // Los IDs numéricos se usan en los filtros de consulta (ej: "9"), igual que en los repositorios
        // El ID numérico corresponde a ID_SPONSOR/IdAffinity en las tablas de reportes
        _logger.LogInformation("[Logo] SponsorId no es GUID, usando ID numérico: {SponsorId}", id);
        _logger.LogInformation("[Logo] El ID numérico {SponsorId} corresponde a ID_SPONSOR/IdAffinity en las tablas de reportes", id);
        
        // Obtener nombre desde tablas locales (igual que en consulta)
        nombre = await _nombreSponsorServicio.ObtenerNombrePorIdAsync(id, cancellationToken);
        
        // Intentar obtener LogoUrl desde CompaniaNegocio usando IdAffinity mediante gRPC
        if (int.TryParse(id, out var idAffinity))
        {
            try
            {
                var (encontrado, nombreDesdeGrpc, logoUrl) = await _usuariosGrpcClient.ObtenerLogoUrlPorIdAffinityAsync(idAffinity, cancellationToken);
                _logger.LogInformation("[Logo] gRPC por IdAffinity retornó Encontrado={Encontrado}, NombreCompania={Nombre}, LogoUrl={LogoUrl}",
                    encontrado, nombreDesdeGrpc ?? "(null)", logoUrl ?? "(null)");

                // Usar el nombre desde gRPC si está disponible (más confiable que el de las tablas de reportes)
                if (!string.IsNullOrWhiteSpace(nombreDesdeGrpc))
                {
                    nombre = nombreDesdeGrpc;
                }

                if (encontrado && !string.IsNullOrWhiteSpace(logoUrl))
                {
                    _logger.LogInformation("[Logo] Descargando imagen desde URL: {Url}", logoUrl);
                    logoBytes = await DescargarImagenDesdeUrlAsync(logoUrl, cancellationToken);

                    if (logoBytes == null || logoBytes.Length == 0)
                    {
                        _logger.LogWarning("[Logo] No se pudo descargar la imagen del logo desde la URL para IdAffinity: {IdAffinity}", idAffinity);
                    }
                    else
                    {
                        _logger.LogInformation("[Logo] Descarga OK, bytes recibidos: {Length}", logoBytes.Length);
                    }
                }
                else
                {
                    _logger.LogInformation("[Logo] LogoUrl no disponible para IdAffinity: {IdAffinity}", idAffinity);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Logo] Error al obtener LogoUrl por IdAffinity para SponsorId: {SponsorId}", id);
                // Continuar sin logo si hay error en gRPC
            }
        }

        _logger.LogInformation("[Logo] Retornando para ID numérico: Nombre={Nombre}, LogoBytes={LogoLength}",
            nombre ?? "(null)", logoBytes?.Length ?? 0);
        return (nombre, logoBytes);
    }

    /// <summary>
    /// Descarga la imagen desde la URL del blob.
    /// </summary>
    private async Task<byte[]?> DescargarImagenDesdeUrlAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("[Logo] Iniciando descarga de imagen desde URL: {Url}", url);
            using var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            var bytes = await client.GetByteArrayAsync(new Uri(url), cancellationToken);
            _logger.LogInformation("[Logo] Descarga exitosa: {Length} bytes recibidos", bytes.Length);
            return bytes;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Logo] Error al descargar imagen desde URL: {Url}", url);
            return null;
        }
    }
}
