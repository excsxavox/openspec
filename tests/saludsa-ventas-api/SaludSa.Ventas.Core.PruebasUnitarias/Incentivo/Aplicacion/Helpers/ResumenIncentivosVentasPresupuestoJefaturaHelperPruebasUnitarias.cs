using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="ResumenIncentivosVentasPresupuestoJefaturaHelper"/>.
/// </summary>
public class ResumenIncentivosVentasPresupuestoJefaturaHelperPruebasUnitarias
{
    [Fact]
    public void IntentarObtenerValoresPresupuestoYCumplimiento_SinFilas_DeberiaRetornarFalso()
    {
        var ok = ResumenIncentivosVentasPresupuestoJefaturaHelper.IntentarObtenerValoresPresupuestoYCumplimiento(
            Array.Empty<ParametroIncentivoDto>(),
            out var presupuesto,
            out var cumplimiento);

        Assert.False(ok);
        Assert.Equal(0m, presupuesto);
        Assert.Null(cumplimiento);
    }

    [Fact]
    public void IntentarObtenerValoresPresupuestoYCumplimiento_ConMetaYOpcionalCumplimiento_DeberiaParsear()
    {
        var filas = new List<ParametroIncentivoDto>
        {
            new()
            {
                TipoParametro = ResumenIncentivosVentasMensualConstantes.TipoParametroPresupuestoInformeJefatura,
                Tipo = ResumenIncentivosVentasMensualConstantes.TipoRegistroParametroPresupuestoMeta,
                Valor = "150"
            },
            new()
            {
                TipoParametro = ResumenIncentivosVentasMensualConstantes.TipoParametroPresupuestoInformeJefatura,
                Tipo = ResumenIncentivosVentasMensualConstantes.TipoRegistroParametroCumplimiento,
                Valor = "0.95"
            }
        };

        var ok = ResumenIncentivosVentasPresupuestoJefaturaHelper.IntentarObtenerValoresPresupuestoYCumplimiento(
            filas,
            out var presupuesto,
            out var cumplimiento);

        Assert.True(ok);
        Assert.Equal(150m, presupuesto);
        Assert.Equal(0.95m, cumplimiento);
    }

    [Fact]
    public void CalcularPorcentajeCumplimientoPresupuestoEquipo_MetaEquipo50YVentas50_DeberiaSer100PorCiento()
    {
        var pct = ResumenIncentivosVentasPresupuestoJefaturaHelper.CalcularPorcentajeCumplimientoPresupuestoEquipo(
            totalVentasEquipo: 50,
            numeroVendedores: 5,
            valorPresupuesto: 10m);

        Assert.Equal(100m, pct);
    }

    [Fact]
    public void CalcularPorcentajeCumplimientoPresupuestoEquipo_MetaEquipo100YVentas50_DeberiaSer50PorCiento()
    {
        var pct = ResumenIncentivosVentasPresupuestoJefaturaHelper.CalcularPorcentajeCumplimientoPresupuestoEquipo(
            totalVentasEquipo: 50,
            numeroVendedores: 10,
            valorPresupuesto: 10m);

        Assert.Equal(50m, pct);
    }

    [Fact]
    public void CalcularPorcentajeCumplimientoPresupuestoEquipo_SinVendedores_DeberiaSerCero()
    {
        var pct = ResumenIncentivosVentasPresupuestoJefaturaHelper.CalcularPorcentajeCumplimientoPresupuestoEquipo(
            totalVentasEquipo: 10,
            numeroVendedores: 0,
            valorPresupuesto: 10m);

        Assert.Equal(0m, pct);
    }
}
