using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo;

public class IncentivoParametroMetaTramoEmparejamientoHelperPruebasUnitarias
{
    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("CMP_VALOR_METAS", 0)]
    [InlineData("CMP_NUMERO_METAS", 0)]
    [InlineData("CMP_VALOR_METAS1", 1)]
    [InlineData("CMP_NUMERO_METAS2", 2)]
    public void ResolverIndiceTramoDesdeParametro_CasosEsperados(string? parametro, int esperado)
    {
        Assert.Equal(esperado, IncentivoParametroMetaTramoEmparejamientoHelper.ResolverIndiceTramoDesdeParametro(parametro));
    }

    [Fact]
    public void Emparejar_AlineaMetasInternacionalPorSufijo()
    {
        var monetarios = new List<ParametroIncentivoDto>
        {
            new()
            {
                Id = Guid.Parse("A6964C08-C891-4F02-9284-19DF5A92B81A"),
                Parametro = "CMP_VALOR_METAS2",
                TipoParametro = "VALOR_MONETARIO",
                Valor = "50.00"
            },
            new()
            {
                Id = Guid.Parse("41F9F82F-8C2B-452A-B1FD-58A67997BBFA"),
                Parametro = "CMP_VALOR_METAS",
                TipoParametro = "VALOR_MONETARIO",
                Valor = "30.00"
            },
            new()
            {
                Id = Guid.Parse("7EB85351-C62E-4EF1-B923-5955FB536DAB"),
                Parametro = "CMP_VALOR_METAS1",
                TipoParametro = "VALOR_MONETARIO",
                Valor = "40.00"
            }
        };
        var cantidades = new List<ParametroIncentivoDto>
        {
            new()
            {
                Id = Guid.Parse("A5281957-7DA2-445C-B8CB-A65DC0D936BD"),
                Parametro = "CMP_NUMERO_METAS",
                TipoParametro = "CANTIDAD",
                Valor = "15.00"
            },
            new()
            {
                Id = Guid.Parse("33CC7E3F-F7F8-4A96-9D9F-A70A37C900BA"),
                Parametro = "CMP_NUMERO_METAS1",
                TipoParametro = "CANTIDAD",
                Valor = "20.00"
            },
            new()
            {
                Id = Guid.Parse("FCDA1345-5CE7-4222-9A25-AA5EEDDCDAFB"),
                Parametro = "CMP_NUMERO_METAS2",
                TipoParametro = "CANTIDAD",
                Valor = "25.00"
            }
        };

        var tramos = IncentivoParametroMetaTramoEmparejamientoHelper.EmparejarValorMonetarioYCantidadPorIndiceTramo(
            monetarios,
            cantidades);

        Assert.Equal(3, tramos.Count);
        var t0 = tramos.Single(t => t.IndiceTramo == 0);
        Assert.Equal("CMP_VALOR_METAS", t0.ValorMonetario!.Parametro);
        Assert.Equal("CMP_NUMERO_METAS", t0.CantidadPuntos!.Parametro);
        var t1 = tramos.Single(t => t.IndiceTramo == 1);
        Assert.Equal("CMP_VALOR_METAS1", t1.ValorMonetario!.Parametro);
        Assert.Equal("CMP_NUMERO_METAS1", t1.CantidadPuntos!.Parametro);
        var t2 = tramos.Single(t => t.IndiceTramo == 2);
        Assert.Equal("CMP_VALOR_METAS2", t2.ValorMonetario!.Parametro);
        Assert.Equal("CMP_NUMERO_METAS2", t2.CantidadPuntos!.Parametro);
    }
}
