using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el IdAffinity de CompaniaNegocio por IdCompania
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
    /// Obtiene el IdAffinity de CompaniaNegocio por IdCompania
    /// Retorna el primer CompaniaNegocio activo encontrado para la compañía
    /// </summary>
    /// <param name="idCompania">IdCompania de la venta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (IdAffinity, Encontrado). IdAffinity será null si no se encuentra o no tiene valor.</returns>
    public async Task<(int? IdAffinity, bool Encontrado)> EjecutarAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        var negocios = await _companiaNegocioRepositorio.ObtenerPorCompaniaAsync(idCompania, cancellationToken);
        
        // Obtener el primer negocio activo con IdAffinity
        var negocioConAffinity = negocios.FirstOrDefault(n => n.IdAffinity.HasValue);
        
        if (negocioConAffinity != null)
        {
            return (negocioConAffinity.IdAffinity, true);
        }

        // Si hay negocios pero ninguno tiene IdAffinity, retornar encontrado pero sin IdAffinity
        if (negocios.Count > 0)
        {
            return (null, true);
        }

        // No se encontró ningún negocio
        return (null, false);
    }
}
