using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Repositorios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="CancelacionesSqlBuilder"/>.
/// </summary>
public class CancelacionesSqlBuilderPruebasUnitarias
{
    private static CancelacionesFiltrosConsulta CrearFiltrosMinimos(DateTime fechaHasta, DateTime? fechaDesde = null, int? tipoCancelacion = null)
    {
        return new CancelacionesFiltrosConsulta(
            fechaDesde,
            fechaHasta,
            Array.Empty<short>(),
            Array.Empty<int>(),
            Array.Empty<int>(),
            Array.Empty<short>(),
            Array.Empty<short>(),
            tipoCancelacion,
            null,
            Array.Empty<string>());
    }

    #region ConstruirConsultaPaginada

    [Fact]
    public void ConstruirConsultaPaginada_TipoCancelacion1_DeberiaUsarTablaAutomaticas()
    {
        var filtros = CrearFiltrosMinimos(new DateTime(2024, 2, 13), new DateTime(2024, 2, 1), 1);

        var (sql, parametros) = CancelacionesSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Contains("sl_rp_cancelaciones_automaticas", sql);
        Assert.DoesNotContain("sl_rp_cancelaciones_retenidas", sql);
        Assert.DoesNotContain("UNION ALL", sql);
        Assert.Contains("ORDER BY FECHA_REGISTRO DESC", sql);
        Assert.Contains("OFFSET @p", sql);
        Assert.Contains("FETCH NEXT @p", sql);
        Assert.True(parametros.Length >= 4);
        Assert.Equal(0, parametros[^2]);
        Assert.Equal(25, parametros[^1]);
    }

    [Fact]
    public void ConstruirConsultaPaginada_TipoCancelacion2_DeberiaUsarTablaRetenidas()
    {
        var filtros = CrearFiltrosMinimos(new DateTime(2024, 2, 13), new DateTime(2024, 2, 1), 2);

        var (sql, parametros) = CancelacionesSqlBuilder.ConstruirConsultaPaginada(filtros, 10, 50);

        Assert.Contains("sl_rp_cancelaciones_retenidas", sql);
        Assert.DoesNotContain("sl_rp_cancelaciones_automaticas", sql);
        Assert.DoesNotContain("UNION ALL", sql);
        Assert.True(parametros.Length >= 4);
        Assert.Equal(10, parametros[^2]);
        Assert.Equal(50, parametros[^1]);
    }

    [Fact]
    public void ConstruirConsultaPaginada_TipoCancelacionNull_DeberiaUsarUnionAllDeAmbasTablas()
    {
        var filtros = CrearFiltrosMinimos(new DateTime(2024, 2, 13), null, null);

        var (sql, parametros) = CancelacionesSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Contains("sl_rp_cancelaciones_automaticas", sql);
        Assert.Contains("sl_rp_cancelaciones_retenidas", sql);
        Assert.Contains("UNION ALL", sql);
        Assert.Contains(") AS U WHERE 1=1", sql);
    }

    [Fact]
    public void ConstruirConsultaPaginada_ConFiltroGruposProducto_DeberiaIncluirFiltroInEnSql()
    {
        var filtros = new CancelacionesFiltrosConsulta(
            null,
            new DateTime(2024, 2, 14),
            new List<short> { 1, 2 },
            Array.Empty<int>(),
            Array.Empty<int>(),
            Array.Empty<short>(),
            Array.Empty<short>(),
            null,
            null,
            Array.Empty<string>());

        var (sql, parametros) = CancelacionesSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Contains("ID_GRUPO_PRODUCTO", sql);
        Assert.Contains(" IN ", sql);
        Assert.True(parametros.Length >= 4);
    }

    [Fact]
    public void ConstruirConsultaPaginada_ConFiltroProductos_DeberiaIncluirFiltroEnSql()
    {
        var filtros = new CancelacionesFiltrosConsulta(
            null,
            new DateTime(2024, 2, 14),
            Array.Empty<short>(),
            new List<int> { 100, 200 },
            Array.Empty<int>(),
            Array.Empty<short>(),
            Array.Empty<short>(),
            null,
            null,
            Array.Empty<string>());

        var (sql, parametros) = CancelacionesSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Contains("ID_PRODUCTO", sql);
        Assert.Contains(" IN ", sql);
    }

    [Fact]
    public void ConstruirConsultaPaginada_ConTipoReporteRetenido_DeberiaIncluirFiltroEstado()
    {
        var filtros = new CancelacionesFiltrosConsulta(
            null,
            new DateTime(2024, 2, 14),
            Array.Empty<short>(),
            Array.Empty<int>(),
            Array.Empty<int>(),
            Array.Empty<short>(),
            Array.Empty<short>(),
            1,
            TipoReporteCancelaciones.Retenido,
            Array.Empty<string>());

        var (sql, parametros) = CancelacionesSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Contains("AMOSTRAR", sql);
        Assert.Contains("UPPER", sql);
        Assert.Contains(parametros, p => p != null && p.ToString() == "RETENIDO");
    }

    [Fact]
    public void ConstruirConsultaPaginada_ConFechaDesdeNull_DeberiaAgregarDBNullComoParametro()
    {
        var filtros = CrearFiltrosMinimos(new DateTime(2024, 2, 13), null, 1);

        var (_, parametros) = CancelacionesSqlBuilder.ConstruirConsultaPaginada(filtros, 0, 25);

        Assert.Equal(DBNull.Value, parametros[0]);
        Assert.Equal(new DateTime(2024, 2, 13), parametros[1]);
    }

    #endregion

    #region ConstruirConsultaConteo

    [Fact]
    public void ConstruirConsultaConteo_DeberiaRetornarSelectCount()
    {
        var filtros = CrearFiltrosMinimos(new DateTime(2024, 2, 13), new DateTime(2024, 2, 1), 1);

        var (sql, parametros) = CancelacionesSqlBuilder.ConstruirConsultaConteo(filtros);

        Assert.StartsWith("SELECT COUNT(1) AS [Value] FROM (", sql);
        Assert.Contains(") AS T", sql);
        Assert.True(parametros.Length >= 2);
    }

    #endregion

    #region ConstruirConsultaExportacion

    [Fact]
    public void ConstruirConsultaExportacion_DeberiaIncluirOrderBySinPaginacion()
    {
        var filtros = CrearFiltrosMinimos(new DateTime(2024, 2, 13), null, 2);

        var (sql, parametros) = CancelacionesSqlBuilder.ConstruirConsultaExportacion(filtros);

        Assert.Contains("ORDER BY FECHA_REGISTRO DESC", sql);
        Assert.DoesNotContain("OFFSET", sql);
        Assert.DoesNotContain("FETCH", sql);
    }

    #endregion

    #region ObtenerPatronesIdJson

    [Fact]
    public void ObtenerPatronesIdJson_ConFiltrosNull_DeberiaRetornarListaVacia()
    {
        var resultado = CancelacionesSqlBuilder.ObtenerPatronesIdJson(null);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ObtenerPatronesIdJson_ConFiltrosVacios_DeberiaRetornarListaVacia()
    {
        var resultado = CancelacionesSqlBuilder.ObtenerPatronesIdJson(new Dictionary<string, JsonElement>());

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ObtenerPatronesIdJson_ConFiltroAgenciaValido_DeberiaRetornarPatronesLike()
    {
        using var doc = JsonDocument.Parse("\"123\"");
        var filtros = new Dictionary<string, JsonElement>
        {
            { "agencia", doc.RootElement.Clone() }
        };

        var resultado = CancelacionesSqlBuilder.ObtenerPatronesIdJson(filtros);

        Assert.NotNull(resultado);
        Assert.True(resultado.Count > 0);
        Assert.Contains("%\"agencia\"", resultado[0]);
    }

    #endregion
}
