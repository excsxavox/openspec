using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el LogoUrl de CompaniaNegocio por IdAffinity (búsqueda inversa).
/// Busca CompaniaNegocio con IdAffinity y rol SPONSOR, retorna el LogoUrl desde la tabla Companias.
/// </summary>
public class ObtenerLogoUrlPorIdAffinityCasoDeUso
{
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;
    private readonly ILogger<ObtenerLogoUrlPorIdAffinityCasoDeUso> _logger;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio.
    /// </summary>
    public ObtenerLogoUrlPorIdAffinityCasoDeUso(
        ICompaniaNegocioRepositorio companiaNegocioRepositorio,
        ILogger<ObtenerLogoUrlPorIdAffinityCasoDeUso> logger)
    {
        _companiaNegocioRepositorio = companiaNegocioRepositorio ?? throw new ArgumentNullException(nameof(companiaNegocioRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Obtiene el LogoUrl y NombreCompania de CompaniaNegocio por IdAffinity.
    /// Busca CompaniaNegocio activos con el IdAffinity especificado y rol SPONSOR.
    /// </summary>
    /// <param name="idAffinity">IdAffinity de CompaniaNegocio (ID_SPONSOR numérico)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (Encontrado, NombreCompania, LogoUrl). Los valores serán null/vacío si no se encuentra.</returns>
    public async Task<(bool Encontrado, string? NombreCompania, string? LogoUrl)> EjecutarAsync(
        int idAffinity,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Buscando CompaniaNegocio por IdAffinity: {IdAffinity}", idAffinity);
        }

        // Buscar CompaniaNegocio por IdAffinity (puede haber múltiples, pero filtramos por rol SPONSOR)
        var negociosConCompania = await _companiaNegocioRepositorio.ObtenerConFiltrosOpcionalesAsync(
            idCodigoRol: null, // No filtramos por GUID de rol, lo haremos por código
            idAffinity: idAffinity,
            cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Resultado de consulta ObtenerConFiltrosOpcionalesAsync. IdAffinity: {IdAffinity}, CantidadRegistros: {CantidadRegistros}", 
                idAffinity, negociosConCompania?.Count ?? 0);
        }

        if (negociosConCompania == null || negociosConCompania.Count == 0)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("No se encontraron CompaniaNegocio con IdAffinity: {IdAffinity}", idAffinity);
            }
            return (false, null, null);
        }

        // Log de todos los registros encontrados para diagnóstico (Information level para asegurar visibilidad)
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Registros encontrados para IdAffinity {IdAffinity}: {Cantidad}", idAffinity, negociosConCompania.Count);
            foreach (var negocio in negociosConCompania)
            {
                _logger.LogInformation("CompaniaNegocio encontrado - IdAffinity: {IdAffinity}, CodigoRol: {CodigoRol}, NombreRol: {NombreRol}, Activo: {Activo}, RazonSocial: {RazonSocial}, LogoUrl: {LogoUrl}",
                    idAffinity,
                    negocio.Negocio?.CodigoRol ?? "(null)",
                    negocio.Negocio?.NombreRol ?? "(null)",
                    negocio.Negocio?.Activo ?? false,
                    negocio.Compania?.RazonSocial ?? "(null)",
                    negocio.Compania?.LogoUrl ?? "(null)");
            }
        }

        // Filtrar por rol SPONSOR (usando NombreRol que contiene "SPONSOR" o CodigoRol que puede ser "SPONSOR")
        // Buscar por NombreRol que contiene "SPONSOR" o CodigoRol igual a "SPONSOR"
        var sponsorNegocio = negociosConCompania
            .FirstOrDefault(n => 
                n.Negocio.Activo &&
                ((n.Negocio.NombreRol != null && n.Negocio.NombreRol.Contains("SPONSOR", StringComparison.OrdinalIgnoreCase)) ||
                 (n.Negocio.CodigoRol != null && n.Negocio.CodigoRol.Equals("SPONSOR", StringComparison.OrdinalIgnoreCase))));

        // Verificar si se encontró un resultado (FirstOrDefault retorna tupla con valores por defecto si no encuentra)
        if (sponsorNegocio.Negocio == null || string.IsNullOrEmpty(sponsorNegocio.Negocio.CodigoRol))
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                var rolesEncontrados = string.Join(", ", negociosConCompania
                    .Where(n => n.Negocio != null)
                    .Select(n => $"{n.Negocio.CodigoRol} (Activo: {n.Negocio.Activo})")
                    .Distinct());
                _logger.LogWarning("No se encontró CompaniaNegocio con rol SPONSOR activo para IdAffinity: {IdAffinity}. Roles encontrados: {RolesEncontrados}", 
                    idAffinity, string.IsNullOrEmpty(rolesEncontrados) ? "(ninguno)" : rolesEncontrados);
            }
            return (false, null, null);
        }

        var (_, compania) = sponsorNegocio;

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("CompaniaNegocio encontrado exitosamente. IdAffinity: {IdAffinity}, RazonSocial: {RazonSocial}, LogoUrl: {LogoUrl}",
                idAffinity, compania.RazonSocial, compania.LogoUrl ?? "(null)");
        }

        // Retornar NombreCompania (RazonSocial) y LogoUrl desde la tabla Companias
        return (true, compania.RazonSocial, compania.LogoUrl);
    }
}
