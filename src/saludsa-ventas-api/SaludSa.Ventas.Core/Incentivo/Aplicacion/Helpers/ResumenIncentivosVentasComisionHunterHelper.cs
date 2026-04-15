using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Comisión Hunter del resumen mensual a partir de parámetros <c>REGLA</c> / <c>COMISION_RANGO_HUNTER_VENTAS</c>.
/// </summary>
public static class ResumenIncentivosVentasComisionHunterHelper
{
    /// <summary>
    /// Suma la comisión de titular solo y titular + familia según tramos por <see cref="ParametroIncentivoDto.RelacionId"/> (id de plan).
    /// </summary>
    /// <param name="parametros">Parámetros vigentes del incentivo.</param>
    /// <param name="ventasTitularSolo">Ventas del mes en plan titular solo.</param>
    /// <param name="ventasTitularFamilia">Ventas del mes en plan titular + familia.</param>
    /// <param name="idPlanTitularSolo">Id numérico del plan titular solo.</param>
    /// <param name="idPlanTitularFamilia">Id numérico del plan titular + familia.</param>
    /// <returns>Suma de comisiones por canal; 0 si no hay tramo aplicable o ids de plan inválidos.</returns>
    public static decimal CalcularComisionTotalPorTramos(
        IReadOnlyList<ParametroIncentivoDto>? parametros,
        int ventasTitularSolo,
        int ventasTitularFamilia,
        int idPlanTitularSolo,
        int idPlanTitularFamilia)
    {
        if (parametros == null || parametros.Count == 0)
            return 0m;

        var tramos = parametros
            .Where(ResumenIncentivosVentasParametrosPlanesHelper.EsFilaTramoComisionHunterVentas)
            .ToList();

        var solo = CalcularComisionParaPlanYVentas(tramos, idPlanTitularSolo, ventasTitularSolo);
        var familia = CalcularComisionParaPlanYVentas(tramos, idPlanTitularFamilia, ventasTitularFamilia);
        return solo + familia;
    }

    /// <summary>
    /// Comisión Hunter para un solo plan y cantidad de ventas (tramos <c>COMISION_RANGO_HUNTER_VENTAS</c> filtrados por <see cref="ParametroIncentivoDto.RelacionId"/>).
    /// </summary>
    /// <param name="parametros">Parámetros vigentes del incentivo.</param>
    /// <param name="idPlan">Identificador numérico del plan (titular solo o titular + familia).</param>
    /// <param name="ventas">Ventas del mes en ese plan.</param>
    /// <returns>Comisión del tramo aplicable o 0 si no hay coincidencia.</returns>
    public static decimal CalcularComisionHunterParaUnPlan(
        IReadOnlyList<ParametroIncentivoDto>? parametros,
        int idPlan,
        int ventas)
    {
        if (parametros == null || parametros.Count == 0 || idPlan <= 0 || ventas <= 0)
            return 0m;

        var tramos = parametros
            .Where(ResumenIncentivosVentasParametrosPlanesHelper.EsFilaTramoComisionHunterVentas)
            .ToList();

        return CalcularComisionParaPlanYVentas(tramos, idPlan, ventas);
    }

    private static decimal CalcularComisionParaPlanYVentas(
        IReadOnlyList<ParametroIncentivoDto> tramos,
        int idPlan,
        int ventas)
    {
        if (idPlan <= 0)
            return 0m;

        var idPlanTexto = idPlan.ToString(CultureInfo.InvariantCulture);
        var ordenados = tramos
            .Where(p => string.Equals(p.RelacionId?.Trim(), idPlanTexto, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => LeerEntero(p.ValorMinimo, int.MaxValue))
            .ToList();

        foreach (var p in ordenados)
        {
            if (!int.TryParse(p.ValorMinimo, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minimo))
                continue;
            if (!int.TryParse(p.ValorMaximo, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maximo))
                continue;
            if (ventas < minimo || ventas > maximo)
                continue;
            if (decimal.TryParse(p.Valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var comision))
                return comision;
        }

        return 0m;
    }

    private static int LeerEntero(string? texto, int valorSiInvalido)
    {
        return int.TryParse(texto, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
            ? n
            : valorSiInvalido;
    }
}
