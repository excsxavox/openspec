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
    private static VentaConPrimeraCuotaCubPorRangoLectura Fila(int idPlan, int idGrupo) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1L,
            new DateTime(2026, 1, 10),
            idPlan,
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
            out var grupos,
            out var planes);

        Assert.False(ok);
        Assert.Empty(grupos);
        Assert.Empty(planes);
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
            out var grupos,
            out var planes);

        Assert.True(ok);
        Assert.Contains(46, grupos);
        Assert.Contains(3, planes);
    }

    [Fact]
    public void FiltrarAgrupadasPorMesPorCriteriosProducto_DeberiaMantenerSoloCoincidenciasOr()
    {
        var junio = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var mes = new VentasPrimeraCuotaCubPorMesLectura(
            junio,
            new List<VentaConPrimeraCuotaCubPorRangoLectura>
            {
                Fila(idPlan: 99, idGrupo: 1),
                Fila(idPlan: 3, idGrupo: 9),
                Fila(idPlan: 5, idGrupo: 46)
            },
            3,
            3);

        var grupos = new HashSet<int> { 46 };
        var planes = new HashSet<int> { 3 };

        var r = IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.FiltrarAgrupadasPorMesPorCriteriosProducto(
            new[] { mes },
            grupos,
            planes);

        Assert.Single(r);
        Assert.Equal(2, r[0].Cantidad);
        Assert.Equal(2, r[0].Filas.Count);
    }
}
