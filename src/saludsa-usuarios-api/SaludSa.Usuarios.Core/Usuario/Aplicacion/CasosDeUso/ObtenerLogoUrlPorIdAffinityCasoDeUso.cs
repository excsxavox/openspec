using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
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
        var negociosConCompania = await BuscarNegociosPorIdAffinityAsync(idAffinity, cancellationToken);

        if (negociosConCompania == null || negociosConCompania.Count == 0)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("No se encontraron CompaniaNegocio con IdAffinity: {IdAffinity}", idAffinity);
            }
            return (false, null, null);
        }

        var sponsorNegocio = BuscarNegocioSponsorActivo(negociosConCompania);

        if (sponsorNegocio.Negocio == null || string.IsNullOrEmpty(sponsorNegocio.Negocio.CodigoRol))
        {
            LogRolesEncontrados(negociosConCompania, idAffinity);
            return (false, null, null);
        }

        return RetornarResultadoExitoso(sponsorNegocio, idAffinity);
    }

    private async Task<List<(CompaniaNegocio Negocio, Compania Compania)>> BuscarNegociosPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken)
    {
        return await _companiaNegocioRepositorio.ObtenerConFiltrosOpcionalesAsync(
            idCodigoRol: null,
            idAffinity: idAffinity,
            cancellationToken);
    }

    private static (CompaniaNegocio Negocio, Compania Compania) BuscarNegocioSponsorActivo(List<(CompaniaNegocio Negocio, Compania Compania)> negociosConCompania)
    {
        return negociosConCompania
            .FirstOrDefault(n => 
                n.Negocio.Activo &&
                EsRolSponsor(n.Negocio));
    }

    private static bool EsRolSponsor(CompaniaNegocio companiaNegocio)
    {
        var negocio = companiaNegocio.Negocio;
        if (negocio == null)
        {
            return false;
        }

        var nombreRol = negocio.NombreRol;
        var codigoRol = negocio.CodigoRol;

        return (nombreRol != null && nombreRol.Contains("SPONSOR", StringComparison.OrdinalIgnoreCase)) ||
               (codigoRol != null && codigoRol.Equals("SPONSOR", StringComparison.OrdinalIgnoreCase));
    }

    private void LogRolesEncontrados(List<(CompaniaNegocio Negocio, Compania Compania)> negociosConCompania, int idAffinity)
    {
        if (!_logger.IsEnabled(LogLevel.Warning))
        {
            return;
        }

        var rolesEncontrados = string.Join(", ", negociosConCompania
            .Where(n => n.Negocio != null)
            .Select(n => $"{n.Negocio.CodigoRol} (Activo: {n.Negocio.Activo})")
            .Distinct());

        _logger.LogWarning("No se encontró CompaniaNegocio con rol SPONSOR activo para IdAffinity: {IdAffinity}. Roles encontrados: {RolesEncontrados}", 
            idAffinity, string.IsNullOrEmpty(rolesEncontrados) ? "(ninguno)" : rolesEncontrados);
    }

    private (bool Encontrado, string? NombreCompania, string? LogoUrl) RetornarResultadoExitoso((CompaniaNegocio Negocio, Compania Compania) sponsorNegocio, int idAffinity)
    {
        var (_, compania) = sponsorNegocio;
        return (true, compania.RazonSocial, compania.LogoUrl);
    }
}
