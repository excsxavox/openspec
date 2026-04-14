using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Lectura de filas <c>IncentivoParametros</c> de presupuesto/cumplimiento y cálculo del % de cumplimiento para informe jefatura.
/// </summary>
public static class ResumenIncentivosVentasPresupuestoJefaturaHelper
{
    /// <summary>
    /// Entre las filas con <see cref="ResumenIncentivosVentasMensualConstantes.TipoParametroPresupuestoInformeJefatura"/>,
    /// obtiene el valor numérico de la fila cuyo <see cref="ParametroIncentivoDto.Tipo"/> coincide con la meta de presupuesto
    /// y opcionalmente el de cumplimiento.
    /// </summary>
    public static bool IntentarObtenerValoresPresupuestoYCumplimiento(
        IReadOnlyList<ParametroIncentivoDto> filas,
        out decimal valorPresupuesto,
        out decimal? valorCumplimiento)
    {
        valorPresupuesto = 0m;
        valorCumplimiento = null;

        var candidatas = filas
            .Where(f => string.Equals(
                f.TipoParametro?.Trim(),
                ResumenIncentivosVentasMensualConstantes.TipoParametroPresupuestoInformeJefatura,
                StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (candidatas.Count == 0)
            return false;

        var filaMeta = candidatas.FirstOrDefault(f => string.Equals(
            f.Tipo?.Trim(),
            ResumenIncentivosVentasMensualConstantes.TipoRegistroParametroPresupuestoMeta,
            StringComparison.OrdinalIgnoreCase));

        if (filaMeta == null || !IntentarParsearDecimal(filaMeta.Valor, out valorPresupuesto) || valorPresupuesto <= 0m)
            return false;

        var filaCumplimiento = candidatas.FirstOrDefault(f => string.Equals(
            f.Tipo?.Trim(),
            ResumenIncentivosVentasMensualConstantes.TipoRegistroParametroCumplimiento,
            StringComparison.OrdinalIgnoreCase));

        if (filaCumplimiento != null && IntentarParsearDecimal(filaCumplimiento.Valor, out var vc))
            valorCumplimiento = vc;

        return true;
    }

    /// <summary>
    /// Porcentaje de cumplimiento: el 100 % es <c>valorPresupuesto × número de vendedores</c> (meta del equipo);
    /// <c>totalVentasEquipo / metaEquipo × 100</c>.
    /// </summary>
    public static decimal CalcularPorcentajeCumplimientoPresupuestoEquipo(
        int totalVentasEquipo,
        int numeroVendedores,
        decimal valorPresupuesto)
    {
        if (totalVentasEquipo < 0 || numeroVendedores <= 0 || valorPresupuesto <= 0m)
            return 0m;

        var metaEquipo = valorPresupuesto * numeroVendedores;
        if (metaEquipo <= 0m)
            return 0m;

        return totalVentasEquipo / metaEquipo * 100m;
    }

    private static bool IntentarParsearDecimal(string? texto, out decimal valor)
    {
        valor = 0m;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        return decimal.TryParse(
            texto.Trim(),
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out valor);
    }
}
