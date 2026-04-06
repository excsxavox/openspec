using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Ids de plan titular desde parametrización del incentivo.
/// </summary>
public static class ResumenIncentivosVentasParametrosPlanesHelper
{
    /// <summary>
    /// Obtiene ids numéricos titular solo y titular + familia.
    /// </summary>
    public static (int IdPlanTitularSolo, int IdPlanTitularFamilia) ObtenerIdPlanesTitularResumenIncentivosVentas(
        IReadOnlyList<ParametroIncentivoDto>? parametros)
    {
        if (parametros == null)
            return (0, 0);

        var entradasValidas = parametros
            .Where(p => !string.IsNullOrWhiteSpace(p.Parametro) && !string.IsNullOrWhiteSpace(p.Valor))
            .Select(p =>
            {
                if (!int.TryParse(p.Valor!.Trim(), out var valor))
                    return (ok: false, param: string.Empty, valor: 0);
                return (ok: true, param: p.Parametro!.Trim(), valor);
            })
            .Where(t => t.ok)
            .ToList();

        var idPlanTitularSolo = entradasValidas
            .Where(t => string.Equals(t.param, ResumenIncentivosVentasMensualConstantes.ParametroIdPlanTitularSolo, StringComparison.OrdinalIgnoreCase))
            .Select(t => t.valor)
            .LastOrDefault();

        var idPlanTitularFamilia = entradasValidas
            .Where(t => string.Equals(t.param, ResumenIncentivosVentasMensualConstantes.ParametroIdPlanTitularFamilia, StringComparison.OrdinalIgnoreCase))
            .Select(t => t.valor)
            .LastOrDefault();

        return (idPlanTitularSolo, idPlanTitularFamilia);
    }
}
