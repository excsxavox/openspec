using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el LogoUrl de CompaniaNegocio por IdAffinity (búsqueda inversa).
/// Busca CompaniaNegocio con IdAffinity y rol SPONSOR, retorna el LogoUrl desde la tabla Companias.
/// </summary>
public class ObtenerLogoUrlPorIdAffinityCasoDeUso
{
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio.
    /// </summary>
    public ObtenerLogoUrlPorIdAffinityCasoDeUso(
        ICompaniaNegocioRepositorio companiaNegocioRepositorio)
    {
        _companiaNegocioRepositorio = companiaNegocioRepositorio ?? throw new ArgumentNullException(nameof(companiaNegocioRepositorio));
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
        // Buscar CompaniaNegocio por IdAffinity (puede haber múltiples, pero filtramos por rol SPONSOR)
        var negociosConCompania = await _companiaNegocioRepositorio.ObtenerConFiltrosOpcionalesAsync(
            idCodigoRol: null, // No filtramos por GUID de rol, lo haremos por código
            idAffinity: idAffinity,
            cancellationToken);

        if (negociosConCompania == null || negociosConCompania.Count == 0)
        {
            return (false, null, null);
        }

        // Filtrar por rol SPONSOR (usando CodigoRol en lugar de GUID)
        var sponsorNegocio = negociosConCompania
            .FirstOrDefault(n => n.Negocio.CodigoRol == "SPONSOR" && n.Negocio.Activo);

        // Verificar si se encontró un resultado (FirstOrDefault retorna tupla con valores por defecto si no encuentra)
        if (sponsorNegocio.Negocio == null || string.IsNullOrEmpty(sponsorNegocio.Negocio.CodigoRol))
        {
            return (false, null, null);
        }

        var (negocio, compania) = sponsorNegocio;

        // Retornar NombreCompania (RazonSocial) y LogoUrl desde la tabla Companias
        return (true, compania.RazonSocial, compania.LogoUrl);
    }
}
