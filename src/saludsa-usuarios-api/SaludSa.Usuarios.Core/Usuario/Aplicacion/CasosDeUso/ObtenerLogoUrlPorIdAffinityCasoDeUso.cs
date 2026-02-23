using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el LogoUrl de CompaniaNegocio por IdAffinity (búsqueda inversa).
/// Busca CompaniaNegocio con IdAffinity y rol SPONSOR, retorna el LogoUrl desde la tabla Companias.
/// </summary>
public class ObtenerLogoUrlPorIdAffinityCasoDeUso : IObtenerLogoUrlPorIdAffinityCasoDeUso
{
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio y el logger.
    /// </summary>
    /// <param name="companiaNegocioRepositorio">Repositorio de CompaniaNegocio.</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones.</param>
    public ObtenerLogoUrlPorIdAffinityCasoDeUso(
        ICompaniaNegocioRepositorio companiaNegocioRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _companiaNegocioRepositorio = companiaNegocioRepositorio ?? throw new ArgumentNullException(nameof(companiaNegocioRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            return (false, null, null);
        }

        var sponsorNegocio = BuscarNegocioSponsorActivo(negociosConCompania);

        if (sponsorNegocio.Negocio == null || string.IsNullOrEmpty(sponsorNegocio.Negocio.CodigoRol))
        {
            return (false, null, null);
        }

        return RetornarResultadoExitoso(sponsorNegocio);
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
        if (companiaNegocio == null)
        {
            return false;
        }

        var nombreRol = companiaNegocio.NombreRol;
        var codigoRol = companiaNegocio.CodigoRol;

        return (nombreRol != null && nombreRol.Contains("SPONSOR", StringComparison.OrdinalIgnoreCase)) ||
               (codigoRol != null && codigoRol.Equals("SPONSOR", StringComparison.OrdinalIgnoreCase));
    }

    private static (bool Encontrado, string? NombreCompania, string? LogoUrl) RetornarResultadoExitoso((CompaniaNegocio Negocio, Compania Compania) sponsorNegocio)
    {
        var (_, compania) = sponsorNegocio;
        return (true, compania.RazonSocial, compania.LogoUrl);
    }
}
