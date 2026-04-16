using System.Globalization;
using System.Text;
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
    /// Orden: filas <c>PLANES_HUNTER</c> con <see cref="ParametroIncentivoDto.Parametro"/> estándar; si faltan, deduce desde tramos
    /// <c>REGLA</c> / <c>COMISION_RANGO_HUNTER_VENTAS</c> (<see cref="ParametroIncentivoDto.RelacionId"/> y nombre de <c>Parametro</c>).
    /// </summary>
    public static (int IdPlanTitularSolo, int IdPlanTitularFamilia) ObtenerIdPlanesTitularResumenIncentivosVentas(
        IReadOnlyList<ParametroIncentivoDto>? parametros)
    {
        if (parametros == null || parametros.Count == 0)
            return (0, 0);

        var (desdePlanesHunter, desdeCualquierTipo) = LeerIdsDesdeParametrosPlanesPorNombre(parametros);
        var solo = desdePlanesHunter.solo > 0 ? desdePlanesHunter.solo : desdeCualquierTipo.solo;
        var familia = desdePlanesHunter.familia > 0 ? desdePlanesHunter.familia : desdeCualquierTipo.familia;

        if (solo > 0 && familia > 0)
            return (solo, familia);

        var (soloComision, familiaComision) = LeerIdsDesdeTramosComisionHunter(parametros);
        if (solo <= 0 && soloComision > 0)
            solo = soloComision;
        if (familia <= 0 && familiaComision > 0)
            familia = familiaComision;

        return (solo, familia);
    }

    /// <summary>
    /// Indica si la fila es un tramo de comisión Hunter (misma lógica que agregación por plan y cálculo de comisión).
    /// </summary>
    public static bool EsFilaTramoComisionHunterVentas(ParametroIncentivoDto p)
    {
        if (!string.Equals(p.Tipo, ResumenIncentivosVentasMensualConstantes.TipoParametroIncentivoRegla, StringComparison.OrdinalIgnoreCase))
            return false;
        if (string.IsNullOrWhiteSpace(p.RelacionId))
            return false;
        return EsTramoComisionHunterRelajado(p);
    }

    /// <summary>
    /// Texto multilínea para logs: filas devueltas por BD, conteos por tipo y si aplicaría fallback por tramos comisión.
    /// </summary>
    public static string ConstruirInformeDiagnosticoParametrosPlanes(IReadOnlyList<ParametroIncentivoDto>? parametros)
    {
        var sb = new StringBuilder(2048);
        if (parametros == null)
        {
            sb.AppendLine("Lista parametros: null.");
            return sb.ToString();
        }

        sb.AppendLine($"Total filas en parametrizacion.Parametros: {parametros.Count}.");
        var (solo, familia) = ObtenerIdPlanesTitularResumenIncentivosVentas(parametros);
        sb.AppendLine($"Ids resueltos para agregacion: IdPlanTitularSolo={solo}, IdPlanTitularFamilia={familia}.");

        var porTipo = parametros.GroupBy(p => string.IsNullOrEmpty(p.Tipo) ? "(vacío)" : p.Tipo.Trim())
            .OrderBy(g => g.Key)
            .Select(g => $"{g.Key}:{g.Count()}");
        sb.AppendLine("Conteo por Tipo: " + string.Join(", ", porTipo));

        var tramosComision = parametros.Count(EsFilaTramoComisionHunterVentas);

        var reglaSinTipoParam = parametros.Count(p =>
            string.Equals(p.Tipo, ResumenIncentivosVentasMensualConstantes.TipoParametroIncentivoRegla, StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(p.TipoParametro));

        sb.AppendLine($"Filas REGLA con TipoParametro=COMISION_RANGO_HUNTER_VENTAS: {tramosComision}.");
        sb.AppendLine($"Filas REGLA con TipoParametro vacío/null: {reglaSinTipoParam} (no califican para fallback por RelacionId).");

        sb.AppendLine("Detalle filas (Id|Tipo|Parametro|TipoParametro|Valor|RelacionId):");
        foreach (var p in parametros.OrderBy(x => x.Tipo).ThenBy(x => x.Parametro))
        {
            sb.Append("  ")
                .Append(p.Id).Append('|')
                .Append(TextoSeguroLog(p.Tipo)).Append('|')
                .Append(TextoSeguroLog(p.Parametro)).Append('|')
                .Append(TextoSeguroLog(p.TipoParametro)).Append('|')
                .Append(TextoSeguroLog(p.Valor, 80)).Append('|')
                .Append(TextoSeguroLog(p.RelacionId))
                .AppendLine();
        }

        return sb.ToString();
    }

    private static string TextoSeguroLog(string? texto, int maximo = 120)
    {
        if (string.IsNullOrEmpty(texto))
            return "(null)";
        var t = texto.Trim().Replace('\r', ' ').Replace('\n', ' ');
        return t.Length <= maximo ? t : t[..maximo] + "…";
    }

    private static ((int solo, int familia) desdePlanesHunter, (int solo, int familia) desdeCualquierTipo)
        LeerIdsDesdeParametrosPlanesPorNombre(IReadOnlyList<ParametroIncentivoDto> parametros)
    {
        var entradas = parametros
            .Where(p => !string.IsNullOrWhiteSpace(p.Parametro))
            .Select(p => (Tipo: p.Tipo, param: p.Parametro!.Trim(), valor: LeerEnteroDesdeTexto(p.Valor)))
            .Where(t => t.valor > 0)
            .ToList();

        bool EsPlanesHunter(string? tipo) =>
            string.Equals(tipo, ResumenIncentivosVentasMensualConstantes.TipoParametroIncentivoPlanesHunter, StringComparison.OrdinalIgnoreCase);

        var desdePlanesHunter = (
            solo: entradas.Where(t => EsPlanesHunter(t.Tipo) && string.Equals(t.param, ResumenIncentivosVentasMensualConstantes.ParametroIdPlanTitularSolo, StringComparison.OrdinalIgnoreCase)).Select(t => t.valor).LastOrDefault(),
            familia: entradas.Where(t => EsPlanesHunter(t.Tipo) && string.Equals(t.param, ResumenIncentivosVentasMensualConstantes.ParametroIdPlanTitularFamilia, StringComparison.OrdinalIgnoreCase)).Select(t => t.valor).LastOrDefault());

        var desdeCualquierTipo = (
            solo: entradas.Where(t => string.Equals(t.param, ResumenIncentivosVentasMensualConstantes.ParametroIdPlanTitularSolo, StringComparison.OrdinalIgnoreCase)).Select(t => t.valor).LastOrDefault(),
            familia: entradas.Where(t => string.Equals(t.param, ResumenIncentivosVentasMensualConstantes.ParametroIdPlanTitularFamilia, StringComparison.OrdinalIgnoreCase)).Select(t => t.valor).LastOrDefault());

        return (desdePlanesHunter, desdeCualquierTipo);
    }

    private static (int solo, int familia) LeerIdsDesdeTramosComisionHunter(IReadOnlyList<ParametroIncentivoDto> parametros)
    {
        var tramos = parametros
            .Where(p =>
                EsFilaTramoComisionHunterVentas(p)
                && !string.IsNullOrWhiteSpace(p.Parametro))
            .ToList();

        var solo = 0;
        var familia = 0;
        foreach (var p in tramos)
        {
            if (!int.TryParse(p.RelacionId!.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var idPlan) || idPlan <= 0)
                continue;

            var nombreParam = p.Parametro!.Trim();
            if (nombreParam.Contains(ResumenIncentivosVentasMensualConstantes.FragmentoParametroComisionTitularFamilia, StringComparison.OrdinalIgnoreCase))
                familia = idPlan;
            else if (nombreParam.Contains(ResumenIncentivosVentasMensualConstantes.FragmentoParametroComisionTitularSolo, StringComparison.OrdinalIgnoreCase))
                solo = idPlan;
        }

        return (solo, familia);
    }

    /// <summary>
    /// Tramo comisión Hunter: <c>TipoParametro</c> explícito o <c>REGLA</c> con <c>TipoParametro</c> vacío y nombre típico en <c>Parametro</c>.
    /// </summary>
    private static bool EsTramoComisionHunterRelajado(ParametroIncentivoDto p)
    {
        if (string.Equals(p.TipoParametro, ResumenIncentivosVentasMensualConstantes.TipoParametroComisionRangoHunterVentas, StringComparison.OrdinalIgnoreCase))
            return true;

        if (!string.IsNullOrWhiteSpace(p.TipoParametro))
            return false;

        var nombre = p.Parametro?.Trim() ?? string.Empty;
        return nombre.Contains(ResumenIncentivosVentasMensualConstantes.PrefijoParametroComisionVentasHunter, StringComparison.OrdinalIgnoreCase);
    }

    private static int LeerEnteroDesdeTexto(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return 0;
        return int.TryParse(texto.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0;
    }
}
