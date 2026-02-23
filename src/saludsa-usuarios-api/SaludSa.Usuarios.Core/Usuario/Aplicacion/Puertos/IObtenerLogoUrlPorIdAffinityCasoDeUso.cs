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
    /// <returns>Tupla con (Encontrado, NombreCompania, LogoUrl)</returns>
    Task<(bool Encontrado, string? NombreCompania, string? LogoUrl)> EjecutarAsync(
        int idAffinity,
        CancellationToken cancellationToken = default);
}
