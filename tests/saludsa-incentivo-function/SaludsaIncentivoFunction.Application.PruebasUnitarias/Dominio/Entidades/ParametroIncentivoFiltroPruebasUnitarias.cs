using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Application.PruebasUnitarias.Dominio.Entidades;

/// <summary>
/// Pruebas unitarias para <see cref="ParametroIncentivoFiltro"/>.
/// </summary>
public class ParametroIncentivoFiltroPruebasUnitarias
{
    [Fact]
    public void Constructor_SinParametros_DeberiaInicializarConNull()
    {
        var parametro = new ParametroIncentivoFiltro();

        Assert.Null(parametro.Valor);
        Assert.Null(parametro.Parametro);
        Assert.Null(parametro.TipoParametro);
        Assert.Null(parametro.CalculoExtra);
        Assert.Null(parametro.Descripcion);
    }

    [Fact]
    public void Constructor_ConTodosLosParametros_DeberiaInicializarPropiedades()
    {
        var parametro = new ParametroIncentivoFiltro(
            valor: "V1",
            parametro: "P1",
            tipoParametro: "T1",
            calculoExtra: "C1",
            descripcion: "D1");

        Assert.Equal("V1", parametro.Valor);
        Assert.Equal("P1", parametro.Parametro);
        Assert.Equal("T1", parametro.TipoParametro);
        Assert.Equal("C1", parametro.CalculoExtra);
        Assert.Equal("D1", parametro.Descripcion);
    }

    [Fact]
    public void Constructor_ConParametrosParciales_DeberiaAsignarSoloLosProporcionados()
    {
        var parametro = new ParametroIncentivoFiltro(valor: "X", tipoParametro: "Y");

        Assert.Equal("X", parametro.Valor);
        Assert.Null(parametro.Parametro);
        Assert.Equal("Y", parametro.TipoParametro);
        Assert.Null(parametro.CalculoExtra);
        Assert.Null(parametro.Descripcion);
    }
}
