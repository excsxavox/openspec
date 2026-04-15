using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

public sealed class ResumenIncentivosVentasPeriodoMultimesValidadorPruebasUnitarias
{
    [Fact]
    public void ObtenerRangosMensuales_UnMes_RetornaUnRango()
    {
        var rangos = ResumenIncentivosVentasPeriodoMultimesValidador.ObtenerRangosMensuales(
            new DateTime(2016, 3, 1),
            new DateTime(2016, 3, 31));

        Assert.Single(rangos);
        Assert.Equal(new DateTime(2016, 3, 1), rangos[0].Inicio);
        Assert.Equal(new DateTime(2016, 3, 31), rangos[0].Fin);
    }

    [Fact]
    public void ObtenerRangosMensuales_TrimestreEneroMarzo2016_RetornaTresMeses()
    {
        var rangos = ResumenIncentivosVentasPeriodoMultimesValidador.ObtenerRangosMensuales(
            new DateTime(2016, 1, 1),
            new DateTime(2016, 3, 31));

        Assert.Equal(3, rangos.Count);
        Assert.Equal(new DateTime(2016, 1, 1), rangos[0].Inicio);
        Assert.Equal(new DateTime(2016, 1, 31), rangos[0].Fin);
        Assert.Equal(new DateTime(2016, 2, 1), rangos[1].Inicio);
        Assert.Equal(new DateTime(2016, 2, 29), rangos[1].Fin);
        Assert.Equal(new DateTime(2016, 3, 1), rangos[2].Inicio);
        Assert.Equal(new DateTime(2016, 3, 31), rangos[2].Fin);
    }

    [Fact]
    public void ObtenerRangosMensuales_AnioCompleto2016_RetornaDoceMeses()
    {
        var rangos = ResumenIncentivosVentasPeriodoMultimesValidador.ObtenerRangosMensuales(
            new DateTime(2016, 1, 1),
            new DateTime(2016, 12, 31));

        Assert.Equal(12, rangos.Count);
        Assert.Equal(new DateTime(2016, 12, 1), rangos[11].Inicio);
        Assert.Equal(new DateTime(2016, 12, 31), rangos[11].Fin);
    }

    [Fact]
    public void ObtenerRangosMensuales_DosMeses_LanzaValidacionDominio()
    {
        var ex = Assert.Throws<ValidacionDominioException>(() =>
            ResumenIncentivosVentasPeriodoMultimesValidador.ObtenerRangosMensuales(
                new DateTime(2016, 1, 1),
                new DateTime(2016, 2, 29)));

        Assert.Contains("1, 3 o 12", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ObtenerRangosMensuales_InicioNoEsDiaUno_LanzaValidacionDominio()
    {
        Assert.Throws<ValidacionDominioException>(() =>
            ResumenIncentivosVentasPeriodoMultimesValidador.ObtenerRangosMensuales(
                new DateTime(2016, 1, 15),
                new DateTime(2016, 3, 31)));
    }
}
