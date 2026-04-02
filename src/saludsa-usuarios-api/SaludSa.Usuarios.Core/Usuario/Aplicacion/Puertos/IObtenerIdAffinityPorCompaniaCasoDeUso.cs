namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener IdAffinity de CompaniaNegocio por IdTenant o por IdCompania (tabla Companias).
/// </summary>
public interface IObtenerIdAffinityPorCompaniaCasoDeUso
{
    /// <summary>
    /// Obtiene el IdAffinity, IdCodigoRol, CodigoRol, NombreCompania, LogoUrl y NombreCarpetaBlob de CompaniaNegocio.
    /// </summary>
    /// <param name="idCompania">IdTenant de CompaniaNegocio o IdCompania de la tabla Companias (FK).</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (IdAffinity, Encontrado, IdCodigoRol, CodigoRol, NombreCompania, LogoUrl, NombreCarpetaBlob, IdTenant del negocio)</returns>
    Task<(int? IdAffinity, bool Encontrado, Guid? IdCodigoRol, string? CodigoRol, string? NombreCompania, string? LogoUrl, string? NombreCarpetaBlob, Guid? IdTenant)> EjecutarAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);
}
