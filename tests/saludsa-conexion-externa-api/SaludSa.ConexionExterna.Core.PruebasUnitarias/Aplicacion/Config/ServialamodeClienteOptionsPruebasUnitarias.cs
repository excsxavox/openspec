using SaludSa.ConexionExterna.Core.Aplicacion.Config;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.Config;

/// <summary>
/// Pruebas unitarias para <see cref="ServialamodeClienteOptions"/>.
/// Verifica que las opciones se instancien y conserven el valor de BaseUrl.
/// </summary>
public class ServialamodeClienteOptionsPruebasUnitarias
{
    [Fact]
    public void BaseUrl_PorDefecto_DeberiaSerCadenaVacia()
    {
        var opciones = new ServialamodeClienteOptions();

        Assert.Equal(string.Empty, opciones.BaseUrl);
    }

    [Fact]
    public void BaseUrl_AsignandoValor_DeberiaConservarValor()
    {
        const string urlEsperada = "https://servialamo.ejemplo.com/api";
        var opciones = new ServialamodeClienteOptions { BaseUrl = urlEsperada };

        Assert.Equal(urlEsperada, opciones.BaseUrl);
    }
}
