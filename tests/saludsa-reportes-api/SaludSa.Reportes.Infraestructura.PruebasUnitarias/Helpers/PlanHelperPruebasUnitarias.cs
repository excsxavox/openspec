using Reportes.Infraestructura.Helpers;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="PlanHelper"/>.
/// </summary>
public class PlanHelperPruebasUnitarias
{
    [Fact]
    public void NormalizarPlanProducto_ConPlanVacio_DeberiaRetornarSinCambio()
    {
        Assert.Null(PlanHelper.NormalizarPlanProducto(null, "Prod"));
        Assert.Equal(string.Empty, PlanHelper.NormalizarPlanProducto(string.Empty, "Prod"));
        Assert.Equal("   ", PlanHelper.NormalizarPlanProducto("   ", "Prod"));
    }

    [Fact]
    public void NormalizarPlanProducto_ConProductoSinPlan_DeberiaUsarNombreProducto()
    {
        var resultado = PlanHelper.NormalizarPlanProducto(
            $"  {PlanHelper.ProductoSinPlan}  ",
            "Mi producto");

        Assert.Equal("Mi producto", resultado);
    }

    [Fact]
    public void NormalizarPlanProducto_ConOtroPlan_DeberiaMantenerPlan()
    {
        var resultado = PlanHelper.NormalizarPlanProducto("Plan Gold", "Mi producto");
        Assert.Equal("Plan Gold", resultado);
    }
}
