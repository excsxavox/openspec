using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Helpers;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Parámetros de filtro para las consultas del reporte de cancelaciones.
/// </summary>
internal readonly record struct CancelacionesFiltrosConsulta(
    DateTime? FechaDesde,
    DateTime FechaHastaExclusiva,
    IReadOnlyList<short> IdsGrupoProducto,
    IReadOnlyList<int> IdsProducto,
    IReadOnlyList<int> IdsPlan,
    IReadOnlyList<short> IdsSponsor,
    IReadOnlyList<short> IdsVendedor,
    int? TipoCancelacion,
    TipoReporteCancelaciones? TipoReporte,
    IReadOnlyList<string> PatronesIdJson);

/// <summary>
/// Helper para filtros del reporte de cancelaciones (patrones IdJson desde filtros dinámicos).
/// La consulta se realiza con LINQ en <see cref="CancelacionesQueryBuilder"/>.
/// </summary>
internal static class CancelacionesSqlBuilder
{
    /// <summary>
    /// Obtiene los patrones LIKE para ID_JSON a partir de FiltrosDinamicos del request.
    /// </summary>
    public static List<string> ObtenerPatronesIdJson(Dictionary<string, System.Text.Json.JsonElement>? filtrosDinamicos)
    {
        var patrones = new List<string>();
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return patrones;
        foreach (var filtro in filtrosDinamicos)
        {
            var lista = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);
            if (lista != null)
                patrones.AddRange(lista);
        }
        return patrones;
    }
}
