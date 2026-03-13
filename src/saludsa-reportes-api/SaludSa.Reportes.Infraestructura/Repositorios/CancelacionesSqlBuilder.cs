using System.Text;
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
/// Construye el SQL parametrizado del reporte de cancelaciones
/// (sl_rp_cancelaciones_automaticas, sl_rp_cancelaciones_retenidas).
/// </summary>
internal static class CancelacionesSqlBuilder
{
    private const string AndClause = " AND ";

    private const string SelectBase = @"
SELECT
  ID_SPONSOR,
  SPONSOR,
  ID_SUCURSAL,
  SUCURSAL,
  ID_VENDEDOR,
  IDENTIFICACION_VENDEDOR,
  NOMBRE_VENDEDOR,
  CIUDAD,
  ID_CLIENTE,
  IDENTIFICACION_TITULAR,
  NOMBRE_TITULAR,
  NUMERO_CERTIFICADO,
  FECHA_VENTA,
  FECHA_COBERTURA_DESDE,
  FECHA_COBERTURA_HASTA,
  FECHA_REGISTRO,
  AMOSTRAR AS ESTADO,
  CUOTAS_COBRADAS,
  EJECUTIVO_CALL_CENTER AS RESPONSABLE_CANCELACION,
  MOTIVO_CANCELACION,
  OBSERVACION_CANCELACION AS OBSERVACIONES,
  CANAL,
  ID_CLIENTE_PLAN_PRODUCTO,
  ID_PLAN AS ID_PLAN_PRODUCTO,
  PLAN AS CMP_PLAN_PRODUCTO,
  ID_PRODUCTO,
  PRODUCTO AS CMP_PRODUCTO,
  ID_GRUPO_PRODUCTO,
  GRUPO_PRODUCTO AS CMP_NOMBRE_GRUPO_PRODUCTO,
  ID_TIPO_CANCELACION,
  ID_JSON,
  DESCRIPCION_JSON";

    private const string TablaAutomaticas = "sl_rp_cancelaciones_automaticas";
    private const string TablaRetenidas = "sl_rp_cancelaciones_retenidas";
    private const string EstadoRetenido = "RETENIDO";
    private const string FromClause = " FROM ";
    private const string WhereClause = " WHERE ";

    /// <summary>
    /// Construye el SQL y parámetros para la consulta paginada.
    /// </summary>
    public static (string Sql, object[] Parametros) ConstruirConsultaPaginada(
        CancelacionesFiltrosConsulta filtros,
        int offset,
        int fetch)
    {
        var parametros = new List<object>();
        var idx = 0;

        var (fromWhere, idxNext) = ConstruirFromYWhere(filtros, parametros, idx);

        parametros.Add(offset);
        parametros.Add(fetch);
        var sql = SelectBase + fromWhere + @"
ORDER BY FECHA_REGISTRO DESC
OFFSET @p" + idxNext + " ROWS FETCH NEXT @p" + (idxNext + 1) + " ROWS ONLY";

        return (sql, parametros.ToArray());
    }

    /// <summary>
    /// Construye el SQL y parámetros para contar el total de filas.
    /// </summary>
    public static (string Sql, object[] Parametros) ConstruirConsultaConteo(CancelacionesFiltrosConsulta filtros)
    {
        var parametros = new List<object>();
        var idx = 0;

        var (fromWhere, _) = ConstruirFromYWhere(filtros, parametros, idx);

        var sql = "SELECT COUNT(1) AS [Value] FROM (" + SelectBase + fromWhere + ") AS T";
        return (sql, parametros.ToArray());
    }

    /// <summary>
    /// Construye el SQL y parámetros para exportación (sin paginación).
    /// </summary>
    public static (string Sql, object[] Parametros) ConstruirConsultaExportacion(CancelacionesFiltrosConsulta filtros)
    {
        var parametros = new List<object>();
        var idx = 0;

        var (fromWhere, _) = ConstruirFromYWhere(filtros, parametros, idx);

        var sql = SelectBase + fromWhere + @"
ORDER BY FECHA_REGISTRO DESC";
        return (sql, parametros.ToArray());
    }

    private static (string FromWhere, int IndiceSiguiente) ConstruirFromYWhere(
        CancelacionesFiltrosConsulta filtros,
        List<object> parametros,
        int indiceInicial)
    {
        parametros.Add(filtros.FechaDesde.HasValue ? (object)filtros.FechaDesde.Value : DBNull.Value);
        parametros.Add(filtros.FechaHastaExclusiva);
        var idx = indiceInicial + 2;

        var filtroFechas = "((FECHA_REGISTRO >= @p" + indiceInicial + " OR @p" + indiceInicial + " IS NULL) AND FECHA_REGISTRO < @p" + (indiceInicial + 1) + ")";

        var prefijo = "";
        var sb = new StringBuilder();

        if (filtros.TipoCancelacion == 1)
        {
            sb.Append(FromClause).Append(TablaAutomaticas).Append(WhereClause).Append(filtroFechas);
        }
        else if (filtros.TipoCancelacion == 2)
        {
            sb.Append(FromClause).Append(TablaRetenidas).Append(WhereClause).Append(filtroFechas);
        }
        else
        {
            prefijo = "U.";
            sb.Append(FromClause).Append("(")
                .Append(SelectBase).Append(FromClause).Append(TablaAutomaticas).Append(WhereClause).Append(filtroFechas)
                .Append(" UNION ALL ")
                .Append(SelectBase).Append(FromClause).Append(TablaRetenidas).Append(WhereClause).Append(filtroFechas)
                .Append(") AS U WHERE 1=1");
        }

        var filtroGruposProducto = ConstruirFiltroInShort(prefijo + "ID_GRUPO_PRODUCTO", filtros.IdsGrupoProducto, parametros, ref idx);
        var filtroProductos = ConstruirFiltroInInt(prefijo + "ID_PRODUCTO", filtros.IdsProducto, parametros, ref idx);
        var filtroPlanes = ConstruirFiltroInInt(prefijo + "ID_PLAN_PRODUCTO", filtros.IdsPlan, parametros, ref idx);
        var filtroSponsors = ConstruirFiltroInShort(prefijo + "ID_SPONSOR", filtros.IdsSponsor, parametros, ref idx);
        var filtroVendedores = ConstruirFiltroInShort(prefijo + "ID_VENDEDOR", filtros.IdsVendedor, parametros, ref idx);
        var filtroIdJson = ConstruirFiltroIdJson(prefijo + "ID_JSON", filtros.PatronesIdJson, parametros, ref idx);
        var filtroTipoReporte = ConstruirFiltroTipoReporte(filtros.TipoReporte, prefijo, parametros, ref idx);

        if (!string.IsNullOrEmpty(filtroGruposProducto))
            sb.Append(AndClause).Append(filtroGruposProducto);
        if (!string.IsNullOrEmpty(filtroProductos))
            sb.Append(AndClause).Append(filtroProductos);
        if (!string.IsNullOrEmpty(filtroPlanes))
            sb.Append(AndClause).Append(filtroPlanes);
        if (!string.IsNullOrEmpty(filtroSponsors))
            sb.Append(AndClause).Append(filtroSponsors);
        if (!string.IsNullOrEmpty(filtroVendedores))
            sb.Append(AndClause).Append(filtroVendedores);
        if (!string.IsNullOrEmpty(filtroTipoReporte))
            sb.Append(AndClause).Append(filtroTipoReporte);
        if (!string.IsNullOrEmpty(filtroIdJson))
            sb.Append(AndClause).Append('(').Append(filtroIdJson).Append(')');

        return (sb.ToString(), idx);
    }

    private static string ConstruirFiltroInInt(string nombreColumna, IReadOnlyList<int> ids, List<object> parametros, ref int idx)
    {
        if (ids == null || ids.Count == 0)
            return "";
        var placeholders = new List<string>();
        foreach (var id in ids)
        {
            placeholders.Add("@p" + idx);
            parametros.Add(id);
            idx++;
        }
        return nombreColumna + " IN (" + string.Join(",", placeholders) + ")";
    }

    private static string ConstruirFiltroInShort(string nombreColumna, IReadOnlyList<short> ids, List<object> parametros, ref int idx)
    {
        if (ids == null || ids.Count == 0)
            return "";
        var placeholders = new List<string>();
        foreach (var id in ids)
        {
            placeholders.Add("@p" + idx);
            parametros.Add(id);
            idx++;
        }
        return nombreColumna + " IN (" + string.Join(",", placeholders) + ")";
    }

    private static string ConstruirFiltroIdJson(string nombreColumna, IReadOnlyList<string> patrones, List<object> parametros, ref int idx)
    {
        if (patrones == null || patrones.Count == 0)
            return "";
        var partes = new List<string>();
        foreach (var patron in patrones)
        {
            partes.Add(nombreColumna + " LIKE @p" + idx);
            parametros.Add(patron);
            idx++;
        }
        return "(" + string.Join(" OR ", partes) + ")";
    }

    private static string ConstruirFiltroTipoReporte(TipoReporteCancelaciones? tipoReporte, string prefijo, List<object> parametros, ref int idx)
    {
        if (!tipoReporte.HasValue || tipoReporte.Value == TipoReporteCancelaciones.Consolidado)
            return "";

        parametros.Add(EstadoRetenido);
        var paramPlaceholder = "@p" + idx;
        idx++;

        var columnaEstado = string.IsNullOrEmpty(prefijo) ? "AMOSTRAR" : prefijo + "ESTADO";

        return tipoReporte.Value switch
        {
            TipoReporteCancelaciones.Retenido => "(" + columnaEstado + " IS NOT NULL AND UPPER(" + columnaEstado + ") = UPPER(" + paramPlaceholder + "))",
            TipoReporteCancelaciones.Cancelado => "(" + columnaEstado + " IS NULL OR UPPER(" + columnaEstado + ") != UPPER(" + paramPlaceholder + "))",
            _ => ""
        };
    }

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
