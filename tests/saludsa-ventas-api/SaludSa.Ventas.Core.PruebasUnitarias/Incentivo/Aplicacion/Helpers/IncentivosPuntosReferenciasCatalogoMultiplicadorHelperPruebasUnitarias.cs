using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="IncentivosPuntosReferenciasCatalogoMultiplicadorHelper"/>.
/// </summary>
public class IncentivosPuntosReferenciasCatalogoMultiplicadorHelperPruebasUnitarias
{
    [Fact]
    public void ResolverMultiplicador_CsvOrdenadoPrimeraCoincidenciaPuntoNumeroPuntos_DevuelveValor()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            FilaPunto("99", "5"),
            FilaPunto("71", "2")
        };

        var r = IncentivosPuntosReferenciasCatalogoMultiplicadorHelper.ResolverMultiplicadorDesdeRelacionIdsPuntos(
            "99,71",
            parametros);

        Assert.Equal(5m, r);
    }

    [Fact]
    public void ResolverMultiplicador_SegundoTokenSiPrimeroSinFila_DevuelveValorSegundo()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            FilaPunto("71", "3")
        };

        var r = IncentivosPuntosReferenciasCatalogoMultiplicadorHelper.ResolverMultiplicadorDesdeRelacionIdsPuntos(
            "99, 71",
            parametros);

        Assert.Equal(3m, r);
    }

    [Fact]
    public void ResolverMultiplicador_ExigeNumeroPuntos_IgnoraOtroTipoParametro()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                Parametro = IncentivosPuntosParametrizacionConstantes.ParametroFilaTipoPuntoCantidad,
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgrade,
                RelacionId = "71",
                Valor = "9"
            },
            FilaPunto("71", "4")
        };

        var r = IncentivosPuntosReferenciasCatalogoMultiplicadorHelper.ResolverMultiplicadorDesdeRelacionIdsPuntos(
            "71",
            parametros);

        Assert.Equal(4m, r);
    }

    [Fact]
    public void ResolverMultiplicador_RelacionIdVacio_DevuelveNull()
    {
        var r = IncentivosPuntosReferenciasCatalogoMultiplicadorHelper.ResolverMultiplicadorDesdeRelacionIdsPuntos(
            null,
            new List<ParametroIncentivoDto> { FilaPunto("1", "1") });

        Assert.Null(r);
    }

    private static ParametroIncentivoDto FilaPunto(string relacionId, string valor) =>
        new()
        {
            Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
            Parametro = IncentivosPuntosParametrizacionConstantes.ParametroFilaTipoPuntoCantidad,
            TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos,
            RelacionId = relacionId,
            Valor = valor
        };
}
