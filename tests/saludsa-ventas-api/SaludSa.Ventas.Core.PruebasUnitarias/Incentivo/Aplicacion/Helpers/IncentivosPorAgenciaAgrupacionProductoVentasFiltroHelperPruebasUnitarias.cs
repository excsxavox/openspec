using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper"/>.
/// </summary>
public class IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelperPruebasUnitarias
{
    private static VentaConPrimeraCuotaCubPorRangoLectura Fila(int idPlan, int idProducto, int idGrupo) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1L,
            new DateTime(2026, 1, 10),
            idPlan,
            idProducto,
            Guid.NewGuid(),
            "estado",
            null,
            1,
            null,
            null,
            idGrupo);

    [Fact]
    public void IntentarObtenerCriteriosAgrupacion_SinFilasAgrupacion_DeberiaRetornarFalse()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Tipo = "META",
                Parametro = "X",
                TipoParametro = "int",
                Valor = "1"
            }
        };

        var ok = IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.IntentarObtenerCriteriosAgrupacion(
            parametros,
            out var criterios);

        Assert.False(ok);
        Assert.Empty(criterios);
    }

    [Fact]
    public void IntentarObtenerCriteriosAgrupacion_ConGrupoYProducto_DeberiaParsearIds()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Tipo = IncentivosPorAgenciaParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                TipoParametro = IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto,
                Parametro = "46",
                Valor = "HOGAR"
            },
            new()
            {
                Tipo = IncentivosPorAgenciaParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                TipoParametro = IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                Parametro = "3",
                Valor = "Familia"
            }
        };

        var ok = IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.IntentarObtenerCriteriosAgrupacion(
            parametros,
            out var criterios);

        Assert.True(ok);
        Assert.Equal(2, criterios.Count);
        Assert.True(criterios[0].EsPorGrupoProducto);
        Assert.Equal(46, criterios[0].IdParametroCatalogo);
        Assert.Empty(criterios[0].IdsDesdeRelacionId);
        Assert.False(criterios[1].EsPorGrupoProducto);
        Assert.Equal(3, criterios[1].IdParametroCatalogo);
    }

    [Fact]
    public void FiltrarAgrupadasPorMesPorCriteriosProducto_DeberiaMantenerSoloCoincidenciasOr()
    {
        var junio = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var mes = new VentasPrimeraCuotaCubPorMesLectura(
            junio,
            new List<VentaConPrimeraCuotaCubPorRangoLectura>
            {
                Fila(idPlan: 99, idProducto: 1, idGrupo: 1),
                Fila(idPlan: 888, idProducto: 3, idGrupo: 9),
                Fila(idPlan: 5, idProducto: 5, idGrupo: 46)
            },
            3,
            3);

        var criterios = new List<IncentivosPorAgenciaAgrupacionCriterioCub>
        {
            new(true, 46, new HashSet<int>()),
            new(false, 3, new HashSet<int>())
        };

        var r = IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.FiltrarAgrupadasPorMesPorCriteriosProducto(
            new[] { mes },
            criterios);

        Assert.Single(r);
        Assert.Equal(2, r[0].Cantidad);
        Assert.Equal(2, r[0].Filas.Count);
    }

    [Fact]
    public void Filtrar_RelacionIdAmpliaProductos_DeberiaIncluirFilaPorLista()
    {
        var junio = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var mes = new VentasPrimeraCuotaCubPorMesLectura(
            junio,
            new List<VentaConPrimeraCuotaCubPorRangoLectura>
            {
                Fila(idPlan: 88, idProducto: 1, idGrupo: 1),
                Fila(idPlan: 999, idProducto: 99, idGrupo: 1)
            },
            2,
            2);

        var criterios = new List<IncentivosPorAgenciaAgrupacionCriterioCub>
        {
            new(false, 5, new HashSet<int> { 99 })
        };

        var r = IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.FiltrarAgrupadasPorMesPorCriteriosProducto(
            new[] { mes },
            criterios);

        Assert.Single(r);
        Assert.Single(r[0].Filas);
        Assert.Equal(99, r[0].Filas[0].IdProducto);
    }
}
