using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Coincidencia de criterios de región/zona contra rutas jerárquicas (filtrado en memoria de filas CUB tras la consulta de ventas en precarga de incentivos por agencia).
/// </summary>
public static class IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper
{
    /// <summary>
    /// Indica si el valor representa «todas» (vacío o texto <see cref="IncentivosPorAgenciaFiltroGeograficoConstantes.ValorTextoSeleccionTodas"/>).
    /// </summary>
    public static bool EsValorFiltroTodas(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor)
            || string.Equals(
                valor.Trim(),
                IncentivosPorAgenciaFiltroGeograficoConstantes.ValorTextoSeleccionTodas,
                StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Evalúa si la ruta o nombre de zona coincide con listas de criterios de región y zona (segmentos separados por <c>&gt;</c>).
    /// </summary>
    public static bool CoincideRutaJerarquiaConCriteriosRegionYZona(
        string? rutaONombreZona,
        IReadOnlyList<string> criteriosRegion,
        IReadOnlyList<string> criteriosZona)
    {
        if (string.IsNullOrWhiteSpace(rutaONombreZona))
        {
            return false;
        }

        var segmentos = rutaONombreZona
            .Split('>', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .ToList();

        if (segmentos.Count == 0)
        {
            segmentos.Add(rutaONombreZona.Trim());
        }

        return CriteriosJerarquiaCumplen(criteriosRegion, segmentos)
            && CriteriosJerarquiaCumplen(criteriosZona, segmentos);
    }

    private static bool CriteriosJerarquiaCumplen(IReadOnlyList<string> criterios, List<string> segmentos)
    {
        if (criterios == null || criterios.Count == 0)
        {
            return true;
        }

        var relevantes = criterios
            .Where(c => !EsValorFiltroTodas(c))
            .Select(c => c.Trim())
            .ToList();

        if (relevantes.Count == 0)
        {
            return true;
        }

        return relevantes.Any(c => segmentos.Any(s => s.Equals(c, StringComparison.OrdinalIgnoreCase)));
    }
}
