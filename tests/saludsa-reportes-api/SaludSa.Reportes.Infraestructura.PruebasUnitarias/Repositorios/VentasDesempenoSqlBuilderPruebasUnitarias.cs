using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Repositorios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="VentasDesempenoSqlBuilder"/>.
/// Verifica que el SQL generado coincida con el query de referencia (FECHA_VENTA en anuladas,
/// CTE detalle con b.* y MAX, HAVING para filtrar filas con actividad).
/// </summary>
public class VentasDesempenoSqlBuilderPruebasUnitarias
{
    private static VentasDesempenoFiltrosConsulta CrearFiltrosBase()
    {
        var fechaDesde = new DateTime(2025, 9, 1);
        var fechaHastaExclusiva = new DateTime(2025, 10, 1);
        return new VentasDesempenoFiltrosConsulta(
            fechaDesde,
            fechaHastaExclusiva,
            Array.Empty<int>(),
            Array.Empty<int>(),
            Array.Empty<int>(),
            Array.Empty<int>(),
            []);
    }

    #region ConstruirConsultaPaginada

    [Fact]
    public void ConstruirConsultaPaginada_ConFiltrosBase_DeberiaIncluirCtesEjecutivosAgenciaVentasCobrosAnuladasBaseDetalleDatos()
    {
        var filtros = CrearFiltrosBase();
        var (sql, parametros) = VentasDesempenoSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Contains("ejecutivos_agencia AS (", sql);
        Assert.Contains("ventas AS (", sql);
        Assert.Contains("cobros AS (", sql);
        Assert.Contains("anuladas AS (", sql);
        Assert.Contains("base AS (", sql);
        Assert.Contains("detalle AS (", sql);
        Assert.Contains("datos AS (", sql);
        Assert.Contains("OFFSET @p2 ROWS FETCH NEXT @p3 ROWS ONLY", sql);
        Assert.Equal(4, parametros.Length);
    }

    [Fact]
    public void ConstruirConsultaPaginada_DeberiaUsarFECHA_VENTAEnSlRpVepAnuladas()
    {
        var filtros = CrearFiltrosBase();
        var (sql, _) = VentasDesempenoSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Contains("sl_rp_vep_anuladas", sql);
        Assert.Contains("FECHA_VENTA", sql);
        Assert.DoesNotContain("FECHA_ANULACION", sql);
    }

    [Fact]
    public void ConstruirConsultaPaginada_DeberiaIncluirClausulaHaving()
    {
        var filtros = CrearFiltrosBase();
        var (sql, _) = VentasDesempenoSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Contains("HAVING SUM(TOTAL_VENDIDAS) > 0 OR SUM(COBROS_MISMO_MES) > 0 OR SUM(COBROS_MES_ANT) > 0", sql);
    }

    [Fact]
    public void ConstruirConsultaPaginada_DeberiaIncluirDetalleConBasteriscoYGroupBySimplificado()
    {
        var filtros = CrearFiltrosBase();
        var (sql, _) = VentasDesempenoSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Contains("b.*,", sql);
        Assert.Contains("GROUP BY b.ID_VENDEDOR, b.ID_SUCURSAL, b.TOTAL_VENDIDAS, b.COBROS_MISMO_MES, b.COBROS_MES_ANT, b.ANULADAS, b.NO_COBRADOS", sql);
    }

    [Fact]
    public void ConstruirConsultaPaginada_ConFiltroSponsor_DeberiaIncluirWhereIdSponsor()
    {
        var filtros = new VentasDesempenoFiltrosConsulta(
            new DateTime(2025, 9, 1),
            new DateTime(2025, 10, 1),
            Array.Empty<int>(),
            [9],
            Array.Empty<int>(),
            Array.Empty<int>(),
            []);
        var (sql, parametros) = VentasDesempenoSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Contains("ID_SPONSOR IN (@p2)", sql);
        Assert.Equal(5, parametros.Length); // fechaDesde, fechaHasta, sponsor, offset, fetch
        Assert.Equal(9, parametros[2]);
    }

    #endregion

    #region ConstruirConsultaConteo

    [Fact]
    public void ConstruirConsultaConteo_ConFiltrosBase_DeberiaIncluirSelectCount()
    {
        var filtros = CrearFiltrosBase();
        var (sql, parametros) = VentasDesempenoSqlBuilder.ConstruirConsultaConteo(filtros);

        Assert.Contains("SELECT COUNT(1) FROM (", sql);
        Assert.Contains(") AS T", sql);
        Assert.Equal(2, parametros.Length);
    }

    [Fact]
    public void ConstruirConsultaConteo_DeberiaUsarFECHA_VENTAEnAnuladas()
    {
        var filtros = CrearFiltrosBase();
        var (sql, _) = VentasDesempenoSqlBuilder.ConstruirConsultaConteo(filtros);

        Assert.Contains("FECHA_VENTA", sql);
        Assert.DoesNotContain("FECHA_ANULACION", sql);
    }

    [Fact]
    public void ConstruirConsultaConteo_DeberiaIncluirClausulaHaving()
    {
        var filtros = CrearFiltrosBase();
        var (sql, _) = VentasDesempenoSqlBuilder.ConstruirConsultaConteo(filtros);

        Assert.Contains("HAVING SUM(TOTAL_VENDIDAS) > 0 OR SUM(COBROS_MISMO_MES) > 0 OR SUM(COBROS_MES_ANT) > 0", sql);
    }

    #endregion

    #region ConstruirConsultaExportacion

    [Fact]
    public void ConstruirConsultaExportacion_ConFiltrosBase_DeberiaIncluirOrderBySinOffsetFetch()
    {
        var filtros = CrearFiltrosBase();
        var (sql, parametros) = VentasDesempenoSqlBuilder.ConstruirConsultaExportacion(filtros);

        Assert.Contains("ORDER BY SUCURSAL, IDENTIFICACION_VENDEDOR, NOMBRE_VENDEDOR, ID_VENDEDOR, ID_SUCURSAL, ID_JSON", sql);
        Assert.DoesNotContain("OFFSET", sql);
        Assert.DoesNotContain("FETCH", sql);
        Assert.Equal(2, parametros.Length);
    }

    [Fact]
    public void ConstruirConsultaExportacion_DeberiaUsarFECHA_VENTAEnAnuladas()
    {
        var filtros = CrearFiltrosBase();
        var (sql, _) = VentasDesempenoSqlBuilder.ConstruirConsultaExportacion(filtros);

        Assert.Contains("FECHA_VENTA", sql);
        Assert.DoesNotContain("FECHA_ANULACION", sql);
    }

    #endregion

    #region ObtenerPatronesIdJson

    [Fact]
    public void ObtenerPatronesIdJson_ConFiltrosDinamicosNull_DeberiaRetornarListaVacia()
    {
        var request = new ReporteVentasDesempenoConsultaRequest("31/12/2025", "01/01/2025")
        {
            FiltrosDinamicos = null
        };

        var resultado = VentasDesempenoSqlBuilder.ObtenerPatronesIdJson(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ObtenerPatronesIdJson_ConFiltrosDinamicosVacios_DeberiaRetornarListaVacia()
    {
        var request = new ReporteVentasDesempenoConsultaRequest("31/12/2025", "01/01/2025")
        {
            FiltrosDinamicos = new Dictionary<string, System.Text.Json.JsonElement>()
        };

        var resultado = VentasDesempenoSqlBuilder.ObtenerPatronesIdJson(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    #endregion
}
