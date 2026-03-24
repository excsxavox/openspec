using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el IdAffinity de CompaniaNegocio por IdTenant
/// NOTA: El parámetro idCompania en realidad es IdTenant de CompaniaNegocio (viene del token JWT)
/// </summary>
public class ObtenerIdAffinityPorCompaniaCasoDeUso : IObtenerIdAffinityPorCompaniaCasoDeUso
{
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;

    public ObtenerIdAffinityPorCompaniaCasoDeUso(
        ICompaniaNegocioRepositorio companiaNegocioRepositorio)
    {
        _companiaNegocioRepositorio = companiaNegocioRepositorio ?? throw new ArgumentNullException(nameof(companiaNegocioRepositorio));
    }

    /// <summary>
    /// Obtiene el IdAffinity, IdCodigoRol, CodigoRol, NombreCompania y LogoUrl de CompaniaNegocio por IdTenant
    /// NOTA: El parámetro idCompania en realidad es IdTenant de CompaniaNegocio (viene del claim id_compania del token)
    /// </summary>
    /// <param name="idCompania">IdTenant de CompaniaNegocio (viene del claim id_compania del token)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (IdAffinity, Encontrado, IdCodigoRol, CodigoRol, NombreCompania, LogoUrl, NombreCarpetaBlob). Los valores serán null si no se encuentra o no tienen valor.</returns>
    public async Task<(int? IdAffinity, bool Encontrado, Guid? IdCodigoRol, string? CodigoRol, string? NombreCompania, string? LogoUrl, string? NombreCarpetaBlob)> EjecutarAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        // NOTA: idCompania en realidad es IdTenant de CompaniaNegocio
        // Buscar directamente por IdTenant con Compania incluida
        var resultado = await _companiaNegocioRepositorio.ObtenerPorIdConCompaniaAsync(idCompania, cancellationToken);
        
        if (resultado == null)
        {
            return (null, false, null, null, null, null, null);
        }

        var (negocio, compania) = resultado.Value;

        if (!negocio.Activo)
        {
            return (null, false, null, null, null, null, null);
        }

        var nombreCarpetaBlob = string.IsNullOrWhiteSpace(negocio.NombreCarpetaBlob) ? null : negocio.NombreCarpetaBlob.Trim();

        // Retornar IdAffinity, IdCodigoRol, CodigoRol, NombreCompania (RazonSocial), LogoUrl (tabla Companias) y NombreCarpetaBlob (CompaniaNegocio)
        return (negocio.IdAffinity, true, negocio.IdCodigoRol, negocio.CodigoRol, compania.RazonSocial, compania.LogoUrl, nombreCarpetaBlob);
    }
}
