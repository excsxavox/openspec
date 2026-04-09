using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo;

public class IncentivoParametrosPuntosCatalogoPlanHelperPruebasUnitarias
{
    [Fact]
    public void AplicarParametros_FamiliaProtegidaSinPlus_AsignaPuntosSoloAPlanSinPlus()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            Presupuesto("ProductoPuntos_FamiliaProtegida", "3")
        };
        var planes = new Dictionary<int, PlanCompletoInfo>
        {
            [10] = new PlanCompletoInfo
            {
                PlanId = 10,
                PlanNombre = "FP Mensual",
                ProductoNombre = "X",
                GrupoProductoNombre = "Familia Protegida Nómina"
            },
            [11] = new PlanCompletoInfo
            {
                PlanId = 11,
                PlanNombre = "FP Plus",
                GrupoProductoNombre = "Familia Protegida Plus"
            }
        };
        var vn = new Dictionary<int, decimal>();
        var up = new Dictionary<int, decimal>();

        IncentivoParametrosPuntosCatalogoPlanHelper.AplicarParametrosProductoNombradosConPlanesCatalogo(
            parametros,
            planes,
            vn,
            up);

        Assert.Equal(3m, vn[10]);
        Assert.False(vn.ContainsKey(11));
    }

    [Fact]
    public void AplicarParametros_FamiliaProtegidaPlus_PrecedeSobreFamiliaProtegidaMismoPlan()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            Presupuesto("ProductoPuntos_FamiliaProtegida", "1"),
            Presupuesto("ProductoPuntos_FamiliaProtegidaPlus", "9")
        };
        var planes = new Dictionary<int, PlanCompletoInfo>
        {
            [20] = new PlanCompletoInfo
            {
                PlanId = 20,
                GrupoProductoNombre = "Familia Protegida Plus MENSUAL"
            }
        };
        var vn = new Dictionary<int, decimal>();
        var up = new Dictionary<int, decimal>();

        IncentivoParametrosPuntosCatalogoPlanHelper.AplicarParametrosProductoNombradosConPlanesCatalogo(
            parametros,
            planes,
            vn,
            up);

        Assert.Equal(9m, vn[20]);
    }

    [Fact]
    public void ConstruirMapas_ConCatalogo_YParametroNombrado_IntegraConNumerico()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            Presupuesto("99", "5"),
            Presupuesto("ProductoPuntos_HogarProtegido", "2")
        };
        var planes = new Dictionary<int, PlanCompletoInfo>
        {
            [1] = new PlanCompletoInfo { PlanId = 1, GrupoProductoNombre = "Hogar Protegido Básico" }
        };

        var (vn, up, _, _) = IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(parametros, planes);

        Assert.Equal(5m, vn[99]);
        Assert.Equal(2m, vn[1]);
    }

    [Fact]
    public void ConstruirMapas_FilasPuntoRelacionId_AplicaPorPlanYGrupo()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos,
                RelacionId = "10,11",
                Valor = "4",
                VigenciaDesde = new DateOnly(2025, 1, 1)
            },
            new()
            {
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosPorGrupoProducto,
                RelacionId = "7",
                Valor = "2",
                VigenciaDesde = new DateOnly(2025, 1, 1)
            }
        };

        var (vn, up, gN, gU) =
            IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(parametros, null);

        Assert.Equal(4m, vn[10]);
        Assert.Equal(4m, vn[11]);
        Assert.Equal(2m, gN[7]);
        Assert.Empty(up);
        Assert.Empty(gU);
    }

    private static ParametroIncentivoDto Presupuesto(string parametro, string valor) =>
        new()
        {
            Tipo = IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPresupuesto,
            Parametro = parametro,
            Valor = valor,
            TipoParametro = "int"
        };
}
