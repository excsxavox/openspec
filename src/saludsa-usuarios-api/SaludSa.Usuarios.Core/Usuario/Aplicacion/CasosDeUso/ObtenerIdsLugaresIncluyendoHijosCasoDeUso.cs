using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el ID de un lugar y todos los IDs de sus descendientes (para filtro "lugar y sucursales hijas" en ventas).
/// </summary>
public class ObtenerIdsLugaresIncluyendoHijosCasoDeUso : IObtenerIdsLugaresIncluyendoHijosCasoDeUso
{
    private readonly ILugarRepositorio _lugarRepositorio;

    /// <summary>
    /// Constructor del caso de uso.
    /// </summary>
    /// <param name="lugarRepositorio">Repositorio de lugares.</param>
    public ObtenerIdsLugaresIncluyendoHijosCasoDeUso(ILugarRepositorio lugarRepositorio)
    {
        _lugarRepositorio = lugarRepositorio ?? throw new ArgumentNullException(nameof(lugarRepositorio));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> EjecutarAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        if (idLugar == Guid.Empty)
        {
            return Array.Empty<Guid>();
        }

        var lugar = await _lugarRepositorio.ObtenerPorIdAsync(idLugar, cancellationToken);
        if (lugar == null || !lugar.Activo)
        {
            return Array.Empty<Guid>();
        }

        if (idCompania.HasValue && idCompania.Value != Guid.Empty && lugar.IdCompania != idCompania.Value)
        {
            return Array.Empty<Guid>();
        }

        var resultado = new List<Guid> { idLugar };
        await AgregarIdsLugaresDescendientesAsync(idLugar, resultado, cancellationToken);
        return resultado;
    }

    /// <summary>
    /// Agrega recursivamente los IDs de todos los lugares hijos a la lista.
    /// </summary>
    private async Task AgregarIdsLugaresDescendientesAsync(
        Guid idLugarPadre,
        List<Guid> acumulado,
        CancellationToken cancellationToken)
    {
        var hijos = await _lugarRepositorio.ObtenerHijosAsync(idLugarPadre, cancellationToken);
        if (hijos == null || hijos.Count == 0)
        {
            return;
        }

        var idsHijos = hijos.Select(h => h.IdLugar).ToList();
        acumulado.AddRange(idsHijos);
        foreach (var idHijo in idsHijos)
        {
            await AgregarIdsLugaresDescendientesAsync(idHijo, acumulado, cancellationToken);
        }
    }
}
