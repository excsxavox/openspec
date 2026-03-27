using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el IdAffinity de CompaniaNegocio.
/// Acepta <see cref="CompaniaNegocio.IdTenant"/> (token / Ventas) o, si no hay fila, el <see cref="CompaniaNegocio.IdCompania"/> (FK a tabla Companias).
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
    /// Obtiene el IdAffinity, IdCodigoRol, CodigoRol, NombreCompania y LogoUrl de CompaniaNegocio.
    /// </summary>
    /// <param name="idCompania">IdTenant de CompaniaNegocio o, alternativamente, IdCompania de la tabla Companias (FK en CompaniaNegocios).</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con datos del negocio; <c>IdTenant</c> es el persistido en Ventas para zonificación.</returns>
    public async Task<(int? IdAffinity, bool Encontrado, Guid? IdCodigoRol, string? CodigoRol, string? NombreCompania, string? LogoUrl, string? NombreCarpetaBlob, Guid? IdTenant)> EjecutarAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        var resultado = await _companiaNegocioRepositorio
            .ObtenerPorIdConCompaniaAsync(idCompania, cancellationToken)
            .ConfigureAwait(false);

        if (resultado == null)
        {
            resultado = await _companiaNegocioRepositorio
                .ObtenerPrimeroActivoPorIdCompaniaTablaCompaniasAsync(idCompania, cancellationToken)
                .ConfigureAwait(false);
        }

        if (resultado == null)
        {
            return (null, false, null, null, null, null, null, null);
        }

        var (negocio, compania) = resultado.Value;

        if (!negocio.Activo)
        {
            return (null, false, null, null, null, null, null, null);
        }

        var nombreCarpetaBlob = string.IsNullOrWhiteSpace(negocio.NombreCarpetaBlob) ? null : negocio.NombreCarpetaBlob.Trim();

        return (negocio.IdAffinity, true, negocio.IdCodigoRol, negocio.CodigoRol, compania.RazonSocial, compania.LogoUrl, nombreCarpetaBlob, negocio.IdTenant);
    }
}
