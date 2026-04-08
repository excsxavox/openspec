using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

public sealed class ResumenIncentivosVentasMensualFilasFusionHelperPruebasUnitarias
{
    [Fact]
    public void FusionarPorUsuario_DosMesesMismoUsuario_SumaTotalesYNumeroVendedores()
    {
        var id = Guid.NewGuid();
        var mes1 = new List<ResumenIncentivosVentasMensualFilaDto>
        {
            new()
            {
                IdUsuario = id,
                Ciudad = "Quito",
                Departamento = "Pichincha",
                NumeroVendedores = 2,
                TotalVentas = 5,
                VentasTitularSolo = 1,
                VentasTitularFamilia = 4,
                TotalComision = 10.5m,
                ConPresupuesto = true
            }
        };
        var mes2 = new List<ResumenIncentivosVentasMensualFilaDto>
        {
            new()
            {
                IdUsuario = id,
                Ciudad = "Quito",
                Departamento = "Pichincha",
                NumeroVendedores = 3,
                TotalVentas = 7,
                VentasTitularSolo = 2,
                VentasTitularFamilia = 5,
                TotalComision = 4m,
                ConPresupuesto = null
            }
        };

        var resultado = ResumenIncentivosVentasMensualFilasFusionHelper.FusionarPorUsuario(
            new[] { mes1, mes2 });

        var fila = Assert.Single(resultado);
        Assert.Equal(5, fila.NumeroVendedores);
        Assert.Equal(12, fila.TotalVentas);
        Assert.Equal(3, fila.VentasTitularSolo);
        Assert.Equal(9, fila.VentasTitularFamilia);
        Assert.Equal(14.5m, fila.TotalComision);
        Assert.True(fila.ConPresupuesto);
    }

    [Fact]
    public void FusionarPorUsuario_CiudadesDistintas_CombinaSinDuplicar()
    {
        var id = Guid.NewGuid();
        var sep = ResumenIncentivosVentasMensualConstantes.SeparadorTextoMultiLugar;
        var mes1 = new List<ResumenIncentivosVentasMensualFilaDto>
        {
            new() { IdUsuario = id, Ciudad = "Ambato", Departamento = "Tungurahua" }
        };
        var mes2 = new List<ResumenIncentivosVentasMensualFilaDto>
        {
            new() { IdUsuario = id, Ciudad = "Quito", Departamento = "Pichincha" }
        };

        var resultado = ResumenIncentivosVentasMensualFilasFusionHelper.FusionarPorUsuario(
            new[] { mes1, mes2 });

        var fila = Assert.Single(resultado);
        Assert.Contains("Ambato", fila.Ciudad, StringComparison.Ordinal);
        Assert.Contains("Quito", fila.Ciudad, StringComparison.Ordinal);
        Assert.Equal($"Ambato{sep}Quito", fila.Ciudad);
        Assert.Equal($"Pichincha{sep}Tungurahua", fila.Departamento);
    }
}
