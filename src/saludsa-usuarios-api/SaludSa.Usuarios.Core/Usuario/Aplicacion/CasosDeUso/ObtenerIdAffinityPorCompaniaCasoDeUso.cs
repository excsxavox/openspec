using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el IdAffinity de CompaniaNegocio por IdTenant
/// NOTA: El parámetro idCompania en realidad es IdTenant de CompaniaNegocio (viene del token JWT)
/// </summary>
public class ObtenerIdAffinityPorCompaniaCasoDeUso
{
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;

    public ObtenerIdAffinityPorCompaniaCasoDeUso(
        ICompaniaNegocioRepositorio companiaNegocioRepositorio)
    {
        _companiaNegocioRepositorio = companiaNegocioRepositorio ?? throw new ArgumentNullException(nameof(companiaNegocioRepositorio));
    }

    /// <summary>
    /// Obtiene el IdAffinity de CompaniaNegocio por IdTenant
    /// NOTA: El parámetro idCompania en realidad es IdTenant de CompaniaNegocio (viene del claim id_compania del token)
    /// </summary>
    /// <param name="idCompania">IdTenant de CompaniaNegocio (viene del claim id_compania del token)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (IdAffinity, Encontrado). IdAffinity será null si no se encuentra o no tiene valor.</returns>
    public async Task<(int? IdAffinity, bool Encontrado)> EjecutarAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        // NOTA: idCompania en realidad es IdTenant de CompaniaNegocio
        // Buscar directamente por IdTenant (que es el identificador único del tenant)
        var negocio = await _companiaNegocioRepositorio.ObtenerPorIdAsync(idCompania, cancellationToken);
        
        if (negocio == null)
        {
            return (null, false);
        }

        if (!negocio.Activo)
        {
            return (null, false);
        }

        if (negocio.IdAffinity.HasValue)
        {
            return (negocio.IdAffinity, true);
        }

        // Negocio encontrado pero sin IdAffinity
        return (null, true);
    }
}
