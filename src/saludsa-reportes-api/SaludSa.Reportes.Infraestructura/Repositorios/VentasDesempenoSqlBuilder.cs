using System.Text;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Helpers;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Construye el SQL parametrizado del reporte de ventas y desempeño VEP
/// (sl_rp_vep_ventas_base, sl_rp_vep_primer_pago, sl_rp_vep_anuladas).
/// Reutiliza fechas: desde = inicio del día, hasta = fin del día / inicio del siguiente (vía FechaHelper).
/// </summary>
internal static class VentasDesempenoSqlBuilder
{
    /// <summary>
    /// Construye el SQL y la lista de parámetros para la consulta paginada.
    /// </summary>
    /// <param name="fechaDesde">Inicio del día (null = sin filtro desde).</param>
    /// <param name="fechaHastaExclusiva">Inicio del día siguiente al hasta (límite exclusivo).</param>
    /// <param name="idsPlan">IDs de plan para filtro IN (vacío = no filtrar).</param>
    /// <param name="idsSponsor">IDs de sponsor para filtro IN (vacío = no filtrar).</param>
    /// <param name="idsVendedor">IDs de vendedor para filtro IN (vacío = no filtrar).</param>
    /// <param name="idsProducto">IDs de producto para filtro IN (vacío = no filtrar).</param>
    /// <param name="patronesIdJson">Patrones LIKE para ID_JSON (vacío = no filtrar).</param>
    /// <param name="offset">Filas a saltar para paginación.</param>
    /// <param name="fetch">Filas a devolver.</param>
    public static (string Sql, object[] Parametros) ConstruirConsultaPaginada(
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        IReadOnlyList<int> idsPlan,
        IReadOnlyList<int> idsSponsor,
        IReadOnlyList<int> idsVendedor,
        IReadOnlyList<int> idsProducto,
        IReadOnlyList<string> patronesIdJson,
        int offset,
        int fetch)
    {
        var parametros = new List<object>();
        var idx = 0;

        var (withClause, selectFromDatos, idxNext) = ConstruirCtesYSelectBase(
            fechaDesde, fechaHastaExclusiva,
            idsPlan, idsSponsor, idsVendedor, idsProducto, patronesIdJson,
            parametros, idx);

        parametros.Add(offset);
        parametros.Add(fetch);
        var sql = ";" + withClause + selectFromDatos + @"
ORDER BY SUCURSAL, IDENTIFICACION_VENDEDOR, NOMBRE_VENDEDOR, ID_VENDEDOR, ID_SUCURSAL, ID_JSON
OFFSET @p" + idxNext + " ROWS FETCH NEXT @p" + (idxNext + 1) + " ROWS ONLY";

        return (sql, parametros.ToArray());
    }

    /// <summary>
    /// Construye el SQL y parámetros para contar el total de filas (sin ORDER BY ni OFFSET/FETCH).
    /// </summary>
    public static (string Sql, object[] Parametros) ConstruirConsultaConteo(
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        IReadOnlyList<int> idsPlan,
        IReadOnlyList<int> idsSponsor,
        IReadOnlyList<int> idsVendedor,
        IReadOnlyList<int> idsProducto,
        IReadOnlyList<string> patronesIdJson)
    {
        var parametros = new List<object>();
        var idx = 0;

        var (withClause, selectFromDatos, _) = ConstruirCtesYSelectBase(
            fechaDesde, fechaHastaExclusiva,
            idsPlan, idsSponsor, idsVendedor, idsProducto, patronesIdJson,
            parametros, idx);

        return (";" + withClause + " SELECT COUNT(*) FROM (" + selectFromDatos + ") AS T", parametros.ToArray());
    }

    /// <summary>
    /// Construye el SQL y parámetros para traer todos los resultados (exportación), con ORDER BY sin paginación.
    /// </summary>
    public static (string Sql, object[] Parametros) ConstruirConsultaExportacion(
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        IReadOnlyList<int> idsPlan,
        IReadOnlyList<int> idsSponsor,
        IReadOnlyList<int> idsVendedor,
        IReadOnlyList<int> idsProducto,
        IReadOnlyList<string> patronesIdJson)
    {
        var parametros = new List<object>();
        var idx = 0;

        var (withClause, selectFromDatos, _) = ConstruirCtesYSelectBase(
            fechaDesde, fechaHastaExclusiva,
            idsPlan, idsSponsor, idsVendedor, idsProducto, patronesIdJson,
            parametros, idx);

        var sql = ";" + withClause + selectFromDatos + @"
ORDER BY SUCURSAL, IDENTIFICACION_VENDEDOR, NOMBRE_VENDEDOR, ID_VENDEDOR, ID_SUCURSAL, ID_JSON";
        return (sql, parametros.ToArray());
    }

    private static (string WithClause, string SelectFromDatos, int IndiceSiguiente) ConstruirCtesYSelectBase(
        DateTime? fechaDesde,
        DateTime fechaHastaExclusiva,
        IReadOnlyList<int> idsPlan,
        IReadOnlyList<int> idsSponsor,
        IReadOnlyList<int> idsVendedor,
        IReadOnlyList<int> idsProducto,
        IReadOnlyList<string> patronesIdJson,
        List<object> parametros,
        int indiceInicial)
    {
        parametros.Add(fechaDesde.HasValue ? (object)fechaDesde.Value : DBNull.Value);
        parametros.Add(fechaHastaExclusiva);
        var idx = indiceInicial + 2;

        var filtroFechasVigencia = "((FECHA_VIGENCIA >= @p" + indiceInicial + " OR @p" + indiceInicial + " IS NULL) AND FECHA_VIGENCIA < @p" + (indiceInicial + 1) + ")";
        var filtroFechasPrimerPago = "((FECHA_PRIMER_PAGO >= @p" + indiceInicial + " OR @p" + indiceInicial + " IS NULL) AND FECHA_PRIMER_PAGO < @p" + (indiceInicial + 1) + ")";
        var filtroFechasAnulacion = "((FECHA_ANULACION >= @p" + indiceInicial + " OR @p" + indiceInicial + " IS NULL) AND FECHA_ANULACION < @p" + (indiceInicial + 1) + ")";

        var filtroPlan = ConstruirFiltroIn("ID_PLAN", idsPlan, parametros, ref idx);
        var filtroSponsor = ConstruirFiltroIn("ID_SPONSOR", idsSponsor, parametros, ref idx);
        var filtroVendedor = ConstruirFiltroIn("ID_VENDEDOR", idsVendedor, parametros, ref idx);
        var filtroProducto = ConstruirFiltroIn("ID_PRODUCTO", idsProducto, parametros, ref idx);
        var filtroIdJson = ConstruirFiltroIdJson(patronesIdJson, parametros, ref idx);

        var andPlan = string.IsNullOrEmpty(filtroPlan) ? "" : " AND " + filtroPlan;
        var andSponsor = string.IsNullOrEmpty(filtroSponsor) ? "" : " AND " + filtroSponsor;
        var andVendedor = string.IsNullOrEmpty(filtroVendedor) ? "" : " AND " + filtroVendedor;
        var andProducto = string.IsNullOrEmpty(filtroProducto) ? "" : " AND " + filtroProducto;
        var andIdJson = string.IsNullOrEmpty(filtroIdJson) ? "" : " AND " + filtroIdJson;

        const string PlanCol = "[PLAN]";
        var sbWith = new StringBuilder();
        sbWith.Append(@"
WITH 
ejecutivos_agencia AS (
   SELECT DISTINCT ID_VENDEDOR, ID_SUCURSAL FROM sl_rp_vep_ventas_base 
   WHERE ");
        sbWith.Append(filtroFechasVigencia).Append(andPlan).Append(andSponsor).Append(andVendedor).Append(andProducto).Append(andIdJson).Append(@"
   UNION
   SELECT DISTINCT ID_VENDEDOR, ID_SUCURSAL FROM sl_rp_vep_primer_pago 
   WHERE ").Append(filtroFechasPrimerPago).Append(andPlan).Append(andSponsor).Append(andVendedor).Append(andProducto).Append(andIdJson).Append(@"
   UNION
   SELECT DISTINCT ID_VENDEDOR, ID_SUCURSAL FROM sl_rp_vep_anuladas 
   WHERE ").Append(filtroFechasAnulacion).Append(andPlan).Append(andSponsor).Append(andVendedor).Append(andProducto).Append(andIdJson).Append(@"
),
ventas AS (
   SELECT ID_VENDEDOR, ID_SUCURSAL, COUNT(*) AS TOTAL_VENDIDAS
   FROM sl_rp_vep_ventas_base
   WHERE ").Append(filtroFechasVigencia).Append(andPlan).Append(andSponsor).Append(andVendedor).Append(andProducto).Append(andIdJson).Append(@"
   GROUP BY ID_VENDEDOR, ID_SUCURSAL
),
cobros AS (
   SELECT p.ID_VENDEDOR, p.ID_SUCURSAL,
   COUNT(CASE WHEN p.ANIO_PRIMER_PAGO=YEAR(v.FECHA_VIGENCIA) AND p.MES_PRIMER_PAGO=MONTH(v.FECHA_VIGENCIA) THEN 1 END) AS COBROS_MISMO_MES,
   COUNT(CASE WHEN p.ANIO_PRIMER_PAGO != YEAR(v.FECHA_VIGENCIA) OR p.MES_PRIMER_PAGO != MONTH(v.FECHA_VIGENCIA) THEN 1 END) AS COBROS_MES_ANT
   FROM sl_rp_vep_primer_pago p
   INNER JOIN sl_rp_vep_ventas_base v ON p.ID_CLIENTE_PLAN_PRODUCTO=v.ID_CLIENTE_PLAN_PRODUCTO
   AND ").Append("((v.FECHA_VIGENCIA >= @p" + indiceInicial + " OR @p" + indiceInicial + " IS NULL) AND v.FECHA_VIGENCIA < @p" + (indiceInicial + 1) + ")").Append(andPlan.Replace("ID_PLAN", "v.ID_PLAN")).Append(andSponsor.Replace("ID_SPONSOR", "v.ID_SPONSOR")).Append(andVendedor.Replace("ID_VENDEDOR", "v.ID_VENDEDOR")).Append(andProducto.Replace("ID_PRODUCTO", "v.ID_PRODUCTO")).Append(andIdJson.Replace("ID_JSON", "v.ID_JSON")).Append(@"
   WHERE ").Append(filtroFechasPrimerPago.Replace("FECHA_PRIMER_PAGO", "p.FECHA_PRIMER_PAGO")).Append(andPlan.Replace("ID_PLAN", "p.ID_PLAN")).Append(andSponsor.Replace("ID_SPONSOR", "p.ID_SPONSOR")).Append(andVendedor.Replace("ID_VENDEDOR", "p.ID_VENDEDOR")).Append(andProducto.Replace("ID_PRODUCTO", "p.ID_PRODUCTO")).Append(andIdJson.Replace("ID_JSON", "p.ID_JSON")).Append(@"
   GROUP BY p.ID_VENDEDOR, p.ID_SUCURSAL
),
anuladas AS (
   SELECT ID_VENDEDOR, ID_SUCURSAL, COUNT(*) AS ANULADAS
   FROM sl_rp_vep_anuladas
   WHERE ").Append(filtroFechasAnulacion).Append(andPlan).Append(andSponsor).Append(andVendedor).Append(andProducto).Append(andIdJson).Append(@"
   GROUP BY ID_VENDEDOR, ID_SUCURSAL
),
base AS (
   SELECT ea.ID_VENDEDOR, ea.ID_SUCURSAL, 
   COALESCE(v.TOTAL_VENDIDAS, 0) AS TOTAL_VENDIDAS,
   COALESCE(c.COBROS_MISMO_MES, 0) AS COBROS_MISMO_MES,
   COALESCE(c.COBROS_MES_ANT, 0) AS COBROS_MES_ANT,
   COALESCE(a.ANULADAS, 0) AS ANULADAS,
   COALESCE(v.TOTAL_VENDIDAS, 0) - COALESCE(c.COBROS_MISMO_MES, 0) AS NO_COBRADOS
   FROM ejecutivos_agencia ea
   LEFT JOIN ventas v ON ea.ID_VENDEDOR=v.ID_VENDEDOR AND ea.ID_SUCURSAL=v.ID_SUCURSAL
   LEFT JOIN cobros c ON ea.ID_VENDEDOR=c.ID_VENDEDOR AND ea.ID_SUCURSAL=c.ID_SUCURSAL
   LEFT JOIN anuladas a ON ea.ID_VENDEDOR=a.ID_VENDEDOR AND ea.ID_SUCURSAL=a.ID_SUCURSAL
),
detalle AS (
   SELECT 
   b.ID_VENDEDOR, b.ID_SUCURSAL, b.TOTAL_VENDIDAS, b.COBROS_MISMO_MES, b.COBROS_MES_ANT, b.ANULADAS, b.NO_COBRADOS,
   MAX(v_aux.NOMBRE_VENDEDOR) AS NOMBRE_VENDEDOR,
   MAX(v_aux.IDENTIFICACION_VENDEDOR) AS IDENTIFICACION_VENDEDOR,
   MAX(v_aux.CARGO_VENDEDOR) AS CARGO_VENDEDOR,
   CASE WHEN b.ID_SUCURSAL=4 THEN 'PASAPORTES' ELSE MAX(v_aux.SUCURSAL) END AS SUCURSAL,
   MAX(v_aux.ID_SPONSOR) AS ID_SPONSOR,
   v_aux.ID_PLAN,
   v_aux.").Append(PlanCol).Append(@",
   v_aux.ID_GRUPO_PRODUCTO,
   v_aux.GRUPO_PRODUCTO,
   v_aux.ID_PRODUCTO,
   v_aux.PRODUCTO,
   MAX(v_aux.ID_JSON) AS ID_JSON,
   MAX(v_aux.DESCRIPCION_JSON) AS DESCRIPCION_JSON
   FROM base b
   LEFT JOIN sl_rp_vep_ventas_base v_aux ON b.ID_VENDEDOR=v_aux.ID_VENDEDOR AND b.ID_SUCURSAL=v_aux.ID_SUCURSAL
   AND ").Append("((v_aux.FECHA_VIGENCIA >= @p" + indiceInicial + " OR @p" + indiceInicial + " IS NULL) AND v_aux.FECHA_VIGENCIA < @p" + (indiceInicial + 1) + ")").Append(andPlan.Replace("ID_PLAN", "v_aux.ID_PLAN")).Append(andSponsor.Replace("ID_SPONSOR", "v_aux.ID_SPONSOR")).Append(andVendedor.Replace("ID_VENDEDOR", "v_aux.ID_VENDEDOR")).Append(andProducto.Replace("ID_PRODUCTO", "v_aux.ID_PRODUCTO")).Append(andIdJson.Replace("ID_JSON", "v_aux.ID_JSON")).Append(@"
   GROUP BY b.ID_VENDEDOR, b.ID_SUCURSAL, b.TOTAL_VENDIDAS, b.COBROS_MISMO_MES, b.COBROS_MES_ANT, b.ANULADAS, b.NO_COBRADOS,
   v_aux.ID_PLAN, v_aux.").Append(PlanCol).Append(@", v_aux.ID_GRUPO_PRODUCTO, v_aux.GRUPO_PRODUCTO, v_aux.ID_PRODUCTO, v_aux.PRODUCTO
),
datos AS (
   SELECT 
   ID_VENDEDOR, ID_SUCURSAL, TOTAL_VENDIDAS, COBROS_MISMO_MES, NO_COBRADOS, ANULADAS, COBROS_MES_ANT,
   NOMBRE_VENDEDOR, SUCURSAL, IDENTIFICACION_VENDEDOR, CARGO_VENDEDOR,
   ID_SPONSOR, ID_PLAN, ").Append(PlanCol).Append(@" AS PLAN, ID_GRUPO_PRODUCTO, GRUPO_PRODUCTO, ID_PRODUCTO, PRODUCTO, ID_JSON, DESCRIPCION_JSON
   FROM detalle
)
");
        var withClause = sbWith.ToString();

        var sbSelect = new StringBuilder();
        sbSelect.Append(@"
SELECT 
SUCURSAL,
IDENTIFICACION_VENDEDOR,
NOMBRE_VENDEDOR,
CARGO_VENDEDOR,
SUM(TOTAL_VENDIDAS) AS TOTAL_VENDIDAS,
SUM(COBROS_MISMO_MES) AS TOTAL_COBRADAS,
SUM(NO_COBRADOS) AS TOTAL_NO_COBRADAS,
SUM(ANULADAS) AS TOTAL_ANULADAS,
SUM(COBROS_MES_ANT) AS TOTAL_MES_ANT,
ID_VENDEDOR,
ID_SUCURSAL,
ID_JSON,
DESCRIPCION_JSON
FROM datos
WHERE 1=1");
        if (!string.IsNullOrEmpty(filtroSponsor))
            sbSelect.Append(" AND ").Append(filtroSponsor);
        if (!string.IsNullOrEmpty(filtroProducto))
            sbSelect.Append(" AND ").Append(filtroProducto);

        sbSelect.Append(@"
GROUP BY
SUCURSAL, IDENTIFICACION_VENDEDOR, NOMBRE_VENDEDOR, CARGO_VENDEDOR, ID_VENDEDOR, ID_SUCURSAL, ID_JSON, DESCRIPCION_JSON");

        return (withClause, sbSelect.ToString(), idx);
    }

    private static string ConstruirFiltroIn(string nombreColumna, IReadOnlyList<int> ids, List<object> parametros, ref int idx)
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

    private static string ConstruirFiltroIdJson(IReadOnlyList<string> patrones, List<object> parametros, ref int idx)
    {
        if (patrones == null || patrones.Count == 0)
            return "";
        var partes = new List<string>();
        foreach (var patron in patrones)
        {
            partes.Add("ID_JSON LIKE @p" + idx);
            parametros.Add(patron);
            idx++;
        }
        return "(" + string.Join(" OR ", partes) + ")";
    }

    /// <summary>
    /// Obtiene los patrones LIKE para ID_JSON a partir de FiltrosDinamicos del request (misma lógica que FiltrosDinamicosHelper).
    /// </summary>
    public static List<string> ObtenerPatronesIdJson(ReporteVentasDesempenoConsultaRequest request)
    {
        var patrones = new List<string>();
        if (request.FiltrosDinamicos == null || request.FiltrosDinamicos.Count == 0)
            return patrones;
        foreach (var filtro in request.FiltrosDinamicos)
        {
            var lista = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);
            if (lista != null)
                patrones.AddRange(lista);
        }
        return patrones;
    }
}
