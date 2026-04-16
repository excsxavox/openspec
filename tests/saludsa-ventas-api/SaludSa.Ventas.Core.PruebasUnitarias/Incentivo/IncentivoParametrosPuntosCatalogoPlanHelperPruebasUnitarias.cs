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
                ProductoId = 1001,
                ProductoNombre = "X",
                GrupoProductoId = 2001,
                GrupoProductoNombre = "Familia Protegida Nómina"
            },
            [11] = new PlanCompletoInfo
            {
                PlanId = 11,
                PlanNombre = "FP Plus",
                ProductoId = 1002,
                GrupoProductoNombre = "Familia Protegida Plus"
            }
        };
        var pN = new Dictionary<int, decimal>();
        var pU = new Dictionary<int, decimal>();
        var gN = new Dictionary<int, decimal>();
        var gU = new Dictionary<int, decimal>();

        IncentivoParametrosPuntosCatalogoPlanHelper.AplicarParametrosProductoNombradosConPlanesCatalogo(
            parametros,
            planes,
            pN,
            pU,
            gN,
            gU);

        Assert.Equal(3m, pN[1001]);
        Assert.Equal(3m, gN[2001]);
        Assert.False(pN.ContainsKey(1002));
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
                ProductoId = 5001,
                GrupoProductoId = 6001,
                GrupoProductoNombre = "Familia Protegida Plus MENSUAL"
            }
        };
        var pN = new Dictionary<int, decimal>();
        var pU = new Dictionary<int, decimal>();
        var gN = new Dictionary<int, decimal>();
        var gU = new Dictionary<int, decimal>();

        IncentivoParametrosPuntosCatalogoPlanHelper.AplicarParametrosProductoNombradosConPlanesCatalogo(
            parametros,
            planes,
            pN,
            pU,
            gN,
            gU);

        Assert.Equal(9m, pN[5001]);
        Assert.Equal(9m, gN[6001]);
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
            [1] = new PlanCompletoInfo
            {
                PlanId = 1,
                ProductoId = 701,
                GrupoProductoId = 801,
                GrupoProductoNombre = "Hogar Protegido Básico"
            }
        };

        var (vn, up, gN, _, pN, _) = IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(parametros, planes);

        Assert.Equal(5m, vn[99]);
        Assert.False(vn.ContainsKey(1));
        Assert.Equal(2m, pN[701]);
        Assert.Equal(2m, gN[801]);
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

        var (vn, up, gN, gU, pN, pU) =
            IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(parametros, null);

        Assert.Equal(4m, vn[10]);
        Assert.Equal(4m, vn[11]);
        Assert.Equal(2m, gN[7]);
        Assert.Empty(up);
        Assert.Empty(gU);
        Assert.Empty(pN);
        Assert.Empty(pU);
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
