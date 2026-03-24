namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener IdAffinity de CompaniaNegocio por IdTenant
/// </summary>
public interface IObtenerIdAffinityPorCompaniaCasoDeUso
{
    /// <summary>
    /// Obtiene el IdAffinity, IdCodigoRol, CodigoRol, NombreCompania, LogoUrl y NombreCarpetaBlob de CompaniaNegocio por IdTenant
    /// </summary>
    /// <param name="idCompania">IdTenant de CompaniaNegocio</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (IdAffinity, Encontrado, IdCodigoRol, CodigoRol, NombreCompania, LogoUrl, NombreCarpetaBlob)</returns>
    Task<(int? IdAffinity, bool Encontrado, Guid? IdCodigoRol, string? CodigoRol, string? NombreCompania, string? LogoUrl, string? NombreCarpetaBlob)> EjecutarAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);
}
