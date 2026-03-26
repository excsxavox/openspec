using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que expande una lista de lugares con todos sus descendientes en la jerarquía.
/// Retorna los IDs enviados más los IDs de sus hijos (para filtrar ventas por lugar y sucursales hijas).
/// </summary>
public class FiltrarUsuariosPorCompaniaYZonificacionCasoDeUso : IFiltrarUsuariosPorCompaniaYZonificacionCasoDeUso
{
    private readonly IObtenerIdsLugaresIncluyendoHijosCasoDeUso _obtenerIdsLugaresIncluyendoHijosCasoDeUso;

    /// <summary>
    /// Inicializa el caso de uso con el caso de uso de jerarquía de lugares.
    /// </summary>
    /// <param name="obtenerIdsLugaresIncluyendoHijosCasoDeUso">Caso de uso para obtener lugar y sus descendientes.</param>
    public FiltrarUsuariosPorCompaniaYZonificacionCasoDeUso(
        IObtenerIdsLugaresIncluyendoHijosCasoDeUso obtenerIdsLugaresIncluyendoHijosCasoDeUso)
    {
        _obtenerIdsLugaresIncluyendoHijosCasoDeUso = obtenerIdsLugaresIncluyendoHijosCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerIdsLugaresIncluyendoHijosCasoDeUso));
    }

    /// <inheritdoc />
    public async Task<FiltrarUsuariosPorCompaniaYZonificacionResponse> EjecutarAsync(
        Guid idTenant,
        IReadOnlyList<Guid> idLugares,
        CancellationToken cancellationToken = default)
    {
        if (idTenant == Guid.Empty)
        {
            return new FiltrarUsuariosPorCompaniaYZonificacionResponse(IdsLugares: Array.Empty<Guid>());
        }

        if (idLugares == null || idLugares.Count == 0)
        {
            return new FiltrarUsuariosPorCompaniaYZonificacionResponse(IdsLugares: Array.Empty<Guid>());
        }

        var idsLugaresExpandidos = new HashSet<Guid>();
        foreach (var idLugar in idLugares)
        {
            if (idLugar == Guid.Empty)
            {
                continue;
            }

            idsLugaresExpandidos.Add(idLugar);

            var idsConHijos = await _obtenerIdsLugaresIncluyendoHijosCasoDeUso.EjecutarAsync(
                idLugar,
                idTenant,
                cancellationToken);

            idsLugaresExpandidos.UnionWith(idsConHijos);
        }

        return new FiltrarUsuariosPorCompaniaYZonificacionResponse(IdsLugares: idsLugaresExpandidos.ToList());
    }
}
