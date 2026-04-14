using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Incorpora filas <c>Tipo=AGRUPACION</c> vigentes que no estén ya en la lista (misma idea que la fusión en repositorio de puntos).
/// </summary>
public static class IncentivoParametrosListaFusionAgrupacionHelper
{
    /// <summary>
    /// Añade cada candidato con <c>Tipo</c> = agrupación y <c>Id</c> aún no presente.
    /// </summary>
    public static void FusionarFilasAgrupacionSiFaltanEnLista(
        List<ParametroIncentivoDto> parametrosLista,
        IReadOnlyList<ParametroIncentivoDto>? candidatosAgrupacion)
    {
        ArgumentNullException.ThrowIfNull(parametrosLista);
        if (candidatosAgrupacion == null || candidatosAgrupacion.Count == 0)
        {
            return;
        }

        var idsPresentes = new HashSet<Guid>(parametrosLista.Select(p => p.Id));
        foreach (var p in candidatosAgrupacion)
        {
            if (!string.Equals(
                    p.Tipo,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (idsPresentes.Contains(p.Id))
            {
                continue;
            }

            parametrosLista.Add(p);
            idsPresentes.Add(p.Id);
        }
    }
}
