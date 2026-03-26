namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener LogoUrl de CompaniaNegocio por IdAffinity
/// </summary>
public interface IObtenerLogoUrlPorIdAffinityCasoDeUso
{
    /// <summary>
    /// Obtiene el LogoUrl y NombreCompania de CompaniaNegocio por IdAffinity
    /// </summary>
    /// <param name="idAffinity">IdAffinity de CompaniaNegocio</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (Encontrado, NombreCompania, LogoUrl, IdTenant del negocio sponsor)</returns>
    Task<(bool Encontrado, string? NombreCompania, string? LogoUrl, Guid? IdTenant)> EjecutarAsync(
        int idAffinity,
        CancellationToken cancellationToken = default);
}
