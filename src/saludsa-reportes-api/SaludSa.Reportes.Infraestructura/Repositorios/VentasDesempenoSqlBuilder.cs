using System.Text;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Helpers;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Parámetros de filtro para las consultas del reporte ventas y desempeño (evita S107).
/// </summary>
internal readonly record struct VentasDesempenoFiltrosConsulta(
    DateTime? FechaDesde,
    DateTime FechaHastaExclusiva,
    IReadOnlyList<int> IdsPlan,
    IReadOnlyList<int> IdsSponsor,
    IReadOnlyList<int> IdsVendedor,
    IReadOnlyList<int> IdsProducto,
    IReadOnlyList<string> PatronesIdJson);

/// <summary>
/// Clave de agrupación del reporte VEP (coincide con el GROUP BY del SELECT final), para filtrar exportación por lotes.
/// </summary>
internal readonly record struct VentasDesempenoClaveExportacion(
    string? Sucursal,
    string? IdentificacionVendedor,
    string? NombreVendedor,
    string? CargoVendedor,
    int? IdVendedor,
    int? IdSucursal,
    string? IdJson,
    string? DescripcionJson);

/// <summary>
/// Construye el SQL parametrizado del reporte de ventas y desempeño VEP
/// (sl_rp_vep_ventas_base, sl_rp_vep_primer_pago, sl_rp_vep_anuladas).
/// Reutiliza fechas: desde = inicio del día, hasta = fin del día / inicio del siguiente (vía FechaHelper).
/// </summary>
internal static class VentasDesempenoSqlBuilder
{
    private const string AndClause = " AND ";

    private enum ModoSelectFinalVentasDesempeno
    {
        AgregadoExportacion,
        SoloClavesAgrupadas
    }

    /// <summary>
    /// Tamaño de lote para exportación en paralelo: cada clave usa 8 parámetros (límite ~2100 en SQL Server).
    /// </summary>
    public const int TamanoPaginaExportacionVentasDesempeno = 200;

    /// <summary>
    /// Construye el SQL y la lista de parámetros para la consulta paginada.
    /// </summary>
    /// <param name="filtros">Filtros de fecha, plan, sponsor, vendedor, producto e ID_JSON.</param>
    /// <param name="offset">Filas a saltar para paginación.</param>
    /// <param name="fetch">Filas a devolver.</param>
    public static (string Sql, object[] Parametros) ConstruirConsultaPaginada(
        VentasDesempenoFiltrosConsulta filtros,
        int offset,
        int fetch)
    {
        var parametros = new List<object>();
        var idx = 0;

        var (withClause, selectFromDatos, idxNext) = ConstruirCtesYSelectBase(
            filtros, parametros, idx, ModoSelectFinalVentasDesempeno.AgregadoExportacion, null);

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
    /// <param name="filtros">Filtros de fecha, plan, sponsor, vendedor, producto e ID_JSON.</param>
    public static (string Sql, object[] Parametros) ConstruirConsultaConteo(VentasDesempenoFiltrosConsulta filtros)
    {
        var parametros = new List<object>();
        var idx = 0;

        var (withClause, selectFromDatos, _) = ConstruirCtesYSelectBase(
            filtros, parametros, idx, ModoSelectFinalVentasDesempeno.AgregadoExportacion, null);

        return (";" + withClause + " SELECT COUNT(1) FROM (" + selectFromDatos + ") AS T", parametros.ToArray());
    }

    /// <summary>
    /// Construye el SQL y parámetros para traer todos los resultados (exportación), con ORDER BY sin paginación.
    /// </summary>
    /// <param name="filtros">Filtros de fecha, plan, sponsor, vendedor, producto e ID_JSON.</param>
    public static (string Sql, object[] Parametros) ConstruirConsultaExportacion(VentasDesempenoFiltrosConsulta filtros)
    {
        var parametros = new List<object>();
        var idx = 0;

        var (withClause, selectFromDatos, _) = ConstruirCtesYSelectBase(
            filtros, parametros, idx, ModoSelectFinalVentasDesempeno.AgregadoExportacion, null);

        var sql = ";" + withClause + selectFromDatos + @"
ORDER BY SUCURSAL, IDENTIFICACION_VENDEDOR, NOMBRE_VENDEDOR, ID_VENDEDOR, ID_SUCURSAL, ID_JSON";
        return (sql, parametros.ToArray());
    }

    /// <summary>
    /// Consulta liviana: solo las columnas del GROUP BY (misma granularidad que la exportación), para armar lotes <c>WHERE</c> sin <c>OFFSET</c>.
    /// </summary>
    public static (string Sql, object[] Parametros) ConstruirConsultaClavesExportacion(VentasDesempenoFiltrosConsulta filtros)
    {
        var parametros = new List<object>();
        var idx = 0;

        var (withClause, selectFromDatos, _) = ConstruirCtesYSelectBase(
            filtros, parametros, idx, ModoSelectFinalVentasDesempeno.SoloClavesAgrupadas, null);

        var sql = ";" + withClause + selectFromDatos + @"
ORDER BY SUCURSAL, IDENTIFICACION_VENDEDOR, NOMBRE_VENDEDOR, ID_VENDEDOR, ID_SUCURSAL, ID_JSON";
        return (sql, parametros.ToArray());
    }

    /// <summary>
    /// Exportación completa restringida a un lote de claves de agrupación (consultas en paralelo con distintas conexiones).
    /// </summary>
    public static (string Sql, object[] Parametros) ConstruirConsultaExportacionPorLoteClaves(
        VentasDesempenoFiltrosConsulta filtros,
        IReadOnlyList<VentasDesempenoClaveExportacion> clavesLote)
    {
        if (clavesLote == null || clavesLote.Count == 0)
            throw new ArgumentException("El lote de claves no puede ser nulo ni vacío.", nameof(clavesLote));

        if (clavesLote.Count > TamanoPaginaExportacionVentasDesempeno)
            throw new ArgumentOutOfRangeException(nameof(clavesLote), clavesLote.Count, "El lote supera el tamaño máximo permitido para parámetros SQL.");

        var parametros = new List<object>();
        var idx = 0;

        var (withClause, selectFromDatos, _) = ConstruirCtesYSelectBase(
            filtros, parametros, idx, ModoSelectFinalVentasDesempeno.AgregadoExportacion, clavesLote);

        var sql = ";" + withClause + selectFromDatos + @"
ORDER BY SUCURSAL, IDENTIFICACION_VENDEDOR, NOMBRE_VENDEDOR, ID_VENDEDOR, ID_SUCURSAL, ID_JSON";
        return (sql, parametros.ToArray());
    }

    private static (string WithClause, string SelectFromDatos, int IndiceSiguiente) ConstruirCtesYSelectBase(
        VentasDesempenoFiltrosConsulta filtros,
        List<object> parametros,
        int indiceInicial,
        ModoSelectFinalVentasDesempeno modoSelect,
        IReadOnlyList<VentasDesempenoClaveExportacion>? clavesFiltro)
    {
        parametros.Add(filtros.FechaDesde.HasValue ? (object)filtros.FechaDesde.Value : DBNull.Value);
        parametros.Add(filtros.FechaHastaExclusiva);
        var idx = indiceInicial + 2;

        var filtroFechasVigencia = "((FECHA_VIGENCIA >= @p" + indiceInicial + " OR @p" + indiceInicial + " IS NULL) AND FECHA_VIGENCIA < @p" + (indiceInicial + 1) + ")";
        var filtroFechasPrimerPago = "((FECHA_PRIMER_PAGO >= @p" + indiceInicial + " OR @p" + indiceInicial + " IS NULL) AND FECHA_PRIMER_PAGO < @p" + (indiceInicial + 1) + ")";
        var filtroFechasVentaAnuladas = "((FECHA_VENTA >= @p" + indiceInicial + " OR @p" + indiceInicial + " IS NULL) AND FECHA_VENTA < @p" + (indiceInicial + 1) + ")";

        var filtroPlan = ConstruirFiltroIn("ID_PLAN", filtros.IdsPlan, parametros, ref idx);
        var filtroSponsor = ConstruirFiltroIn("ID_SPONSOR", filtros.IdsSponsor, parametros, ref idx);
        var filtroVendedor = ConstruirFiltroIn("ID_VENDEDOR", filtros.IdsVendedor, parametros, ref idx);
        var filtroProducto = ConstruirFiltroIn("ID_PRODUCTO", filtros.IdsProducto, parametros, ref idx);
        var filtroIdJson = ConstruirFiltroIdJson(filtros.PatronesIdJson, parametros, ref idx);

        // Según temp.sql: en los CTEs solo se filtra por fechas; el resto (sponsor, plan, vendedor, producto, id_json) solo en el WHERE final.
        const string PlanCol = "[PLAN]";
        var sbWith = new StringBuilder();
        sbWith.Append(@"
WITH 
ejecutivos_agencia AS (
   SELECT DISTINCT ID_VENDEDOR, ID_SUCURSAL FROM sl_rp_vep_ventas_base 
   WHERE ");
        sbWith.Append(filtroFechasVigencia).Append(@"
   UNION
   SELECT DISTINCT ID_VENDEDOR, ID_SUCURSAL FROM sl_rp_vep_primer_pago 
   WHERE ").Append(filtroFechasPrimerPago).Append(@"
   UNION
   SELECT DISTINCT ID_VENDEDOR, ID_SUCURSAL FROM sl_rp_vep_anuladas 
   WHERE ").Append(filtroFechasVentaAnuladas).Append(@"
),
ventas AS (
   SELECT ID_VENDEDOR, ID_SUCURSAL, COUNT(1) AS TOTAL_VENDIDAS
   FROM sl_rp_vep_ventas_base
   WHERE ").Append(filtroFechasVigencia).Append(@"
   GROUP BY ID_VENDEDOR, ID_SUCURSAL
),
cobros AS (
   SELECT p.ID_VENDEDOR, p.ID_SUCURSAL,
   COUNT(CASE WHEN p.ANIO_PRIMER_PAGO=YEAR(v.FECHA_VIGENCIA) AND p.MES_PRIMER_PAGO=MONTH(v.FECHA_VIGENCIA) THEN 1 END) AS COBROS_MISMO_MES,
   COUNT(CASE WHEN p.ANIO_PRIMER_PAGO != YEAR(v.FECHA_VIGENCIA) OR p.MES_PRIMER_PAGO != MONTH(v.FECHA_VIGENCIA) THEN 1 END) AS COBROS_MES_ANT
   FROM sl_rp_vep_primer_pago p
   INNER JOIN sl_rp_vep_ventas_base v ON p.ID_CLIENTE_PLAN_PRODUCTO=v.ID_CLIENTE_PLAN_PRODUCTO
   WHERE ").Append(filtroFechasPrimerPago.Replace("FECHA_PRIMER_PAGO", "p.FECHA_PRIMER_PAGO")).Append(@"
   GROUP BY p.ID_VENDEDOR, p.ID_SUCURSAL
),
anuladas AS (
   SELECT ID_VENDEDOR, ID_SUCURSAL, COUNT(1) AS ANULADAS
   FROM sl_rp_vep_anuladas
   WHERE ").Append(filtroFechasVentaAnuladas).Append(@"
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
   b.*,
   MAX(v_aux.NOMBRE_VENDEDOR) AS NOMBRE_VENDEDOR,
   MAX(v_aux.IDENTIFICACION_VENDEDOR) AS IDENTIFICACION_VENDEDOR,
   MAX(v_aux.CARGO_VENDEDOR) AS CARGO_VENDEDOR,
   CASE WHEN b.ID_SUCURSAL=4 THEN 'PASAPORTES' ELSE MAX(v_aux.SUCURSAL) END AS SUCURSAL,
   MAX(v_aux.ID_SPONSOR) AS ID_SPONSOR,
   MAX(v_aux.ID_PLAN) AS ID_PLAN,
   MAX(v_aux.").Append(PlanCol).Append(@") AS ").Append(PlanCol).Append(@",
   MAX(v_aux.ID_GRUPO_PRODUCTO) AS ID_GRUPO_PRODUCTO,
   MAX(v_aux.GRUPO_PRODUCTO) AS GRUPO_PRODUCTO,
   MAX(v_aux.ID_PRODUCTO) AS ID_PRODUCTO,
   MAX(v_aux.PRODUCTO) AS PRODUCTO,
   MAX(v_aux.ID_JSON) AS ID_JSON,
   MAX(v_aux.DESCRIPCION_JSON) AS DESCRIPCION_JSON
   FROM base b
   LEFT JOIN sl_rp_vep_ventas_base v_aux ON b.ID_VENDEDOR=v_aux.ID_VENDEDOR AND b.ID_SUCURSAL=v_aux.ID_SUCURSAL
   GROUP BY b.ID_VENDEDOR, b.ID_SUCURSAL, b.TOTAL_VENDIDAS, b.COBROS_MISMO_MES, b.COBROS_MES_ANT, b.ANULADAS, b.NO_COBRADOS
),
datos AS (
   SELECT 
   ID_VENDEDOR, ID_SUCURSAL, TOTAL_VENDIDAS, COBROS_MISMO_MES, NO_COBRADOS, ANULADAS, COBROS_MES_ANT,
   NOMBRE_VENDEDOR, SUCURSAL, IDENTIFICACION_VENDEDOR, CARGO_VENDEDOR,
   ID_SPONSOR, ID_PLAN, ").Append(PlanCol).Append(@" AS [PLAN], ID_GRUPO_PRODUCTO, GRUPO_PRODUCTO, ID_PRODUCTO, PRODUCTO, ID_JSON, DESCRIPCION_JSON
   FROM detalle
)
");
        var withClause = sbWith.ToString();

        var sbSelect = new StringBuilder();
        if (modoSelect == ModoSelectFinalVentasDesempeno.SoloClavesAgrupadas)
        {
            sbSelect.Append(@"
SELECT 
SUCURSAL,
IDENTIFICACION_VENDEDOR,
NOMBRE_VENDEDOR,
CARGO_VENDEDOR,
ID_VENDEDOR,
ID_SUCURSAL,
ID_JSON,
DESCRIPCION_JSON
FROM datos
WHERE 1=1");
        }
        else
        {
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
        }

        if (!string.IsNullOrEmpty(filtroSponsor))
            sbSelect.Append(AndClause).Append(filtroSponsor);
        if (!string.IsNullOrEmpty(filtroPlan))
            sbSelect.Append(AndClause).Append(filtroPlan);
        if (!string.IsNullOrEmpty(filtroVendedor))
            sbSelect.Append(AndClause).Append(filtroVendedor);
        if (!string.IsNullOrEmpty(filtroProducto))
            sbSelect.Append(AndClause).Append(filtroProducto);
        if (!string.IsNullOrEmpty(filtroIdJson))
            sbSelect.Append(AndClause).Append('(').Append(filtroIdJson).Append(')');

        if (clavesFiltro != null && clavesFiltro.Count > 0)
            AgregarFiltroWhereClaves(sbSelect, parametros, ref idx, clavesFiltro);

        sbSelect.Append(@"
GROUP BY
SUCURSAL, IDENTIFICACION_VENDEDOR, NOMBRE_VENDEDOR, CARGO_VENDEDOR, ID_VENDEDOR, ID_SUCURSAL, ID_JSON, DESCRIPCION_JSON
HAVING SUM(TOTAL_VENDIDAS) > 0 OR SUM(COBROS_MISMO_MES) > 0 OR SUM(COBROS_MES_ANT) > 0");

        return (withClause, sbSelect.ToString(), idx);
    }

    private static void AgregarFiltroWhereClaves(
        StringBuilder sbSelect,
        List<object> parametros,
        ref int idx,
        IReadOnlyList<VentasDesempenoClaveExportacion> claves)
    {
        sbSelect.Append(AndClause).Append('(');
        for (var i = 0; i < claves.Count; i++)
        {
            if (i > 0)
                sbSelect.Append(" OR ");
            var c = claves[i];
            sbSelect.Append('(');
            AgregarCondicionIgualNullableTexto(sbSelect, parametros, ref idx, "SUCURSAL", c.Sucursal);
            sbSelect.Append(AndClause);
            AgregarCondicionIgualNullableTexto(sbSelect, parametros, ref idx, "IDENTIFICACION_VENDEDOR", c.IdentificacionVendedor);
            sbSelect.Append(AndClause);
            AgregarCondicionIgualNullableTexto(sbSelect, parametros, ref idx, "NOMBRE_VENDEDOR", c.NombreVendedor);
            sbSelect.Append(AndClause);
            AgregarCondicionIgualNullableTexto(sbSelect, parametros, ref idx, "CARGO_VENDEDOR", c.CargoVendedor);
            sbSelect.Append(AndClause);
            AgregarCondicionIgualNullableEntero(sbSelect, parametros, ref idx, "ID_VENDEDOR", c.IdVendedor);
            sbSelect.Append(AndClause);
            AgregarCondicionIgualNullableEntero(sbSelect, parametros, ref idx, "ID_SUCURSAL", c.IdSucursal);
            sbSelect.Append(AndClause);
            AgregarCondicionIgualNullableTexto(sbSelect, parametros, ref idx, "ID_JSON", c.IdJson);
            sbSelect.Append(AndClause);
            AgregarCondicionIgualNullableTexto(sbSelect, parametros, ref idx, "DESCRIPCION_JSON", c.DescripcionJson);
            sbSelect.Append(')');
        }

        sbSelect.Append(')');
    }

    private static void AgregarCondicionIgualNullableTexto(
        StringBuilder sb,
        List<object> parametros,
        ref int idx,
        string columna,
        string? valor)
    {
        sb.Append("((").Append(columna).Append(" = @p").Append(idx).Append(") OR (")
            .Append(columna).Append(" IS NULL AND @p").Append(idx).Append(" IS NULL))");
        parametros.Add(valor == null ? DBNull.Value : valor);
        idx++;
    }

    private static void AgregarCondicionIgualNullableEntero(
        StringBuilder sb,
        List<object> parametros,
        ref int idx,
        string columna,
        int? valor)
    {
        sb.Append("((").Append(columna).Append(" = @p").Append(idx).Append(") OR (")
            .Append(columna).Append(" IS NULL AND @p").Append(idx).Append(" IS NULL))");
        parametros.Add(valor.HasValue ? valor.Value : DBNull.Value);
        idx++;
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
    /// Obtiene los patrones LIKE para ID_JSON a partir de FiltrosDinamicos (zonificación dinámica por sponsor).
    /// Respeta SeleccionadoTodos: los filtros en esa lista no se aplican.
    /// </summary>
    public static List<string> ObtenerPatronesIdJson(ReporteVentasDesempenoConsultaRequest request)
    {
        var patrones = new List<string>();
        var seleccionadoTodos = request.SeleccionadoTodos ?? new List<string>();

        if (request.FiltrosDinamicos == null || request.FiltrosDinamicos.Count == 0)
            return patrones;

        foreach (var filtro in request.FiltrosDinamicos)
        {
            if (seleccionadoTodos.Contains(filtro.Key, StringComparer.OrdinalIgnoreCase))
                continue;

            var lista = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);
            if (lista != null)
                patrones.AddRange(lista);
        }

        return patrones;
    }
}
