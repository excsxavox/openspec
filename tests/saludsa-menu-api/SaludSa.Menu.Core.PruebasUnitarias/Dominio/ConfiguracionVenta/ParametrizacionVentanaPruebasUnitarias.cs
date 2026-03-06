using SaludSa.Menu.Core.Dominio.ConfiguracionVenta;

namespace SaludSa.Menu.Core.PruebasUnitarias.Dominio.ConfiguracionVenta;

/// <summary>
/// Pruebas unitarias para la entidad <see cref="ParametrizacionVentana"/>.
/// </summary>
public class ParametrizacionVentanaPruebasUnitarias
{
    [Fact]
    public void ParametrizacionVentana_Propiedades_DeberianAsignarYLeerCorrectamente()
    {
        var idParam = Guid.NewGuid();
        var idComponente = Guid.NewGuid();
        const string urlJson = "https://storage.blob.core.windows.net/container/config.json";
        const string codigo = "consultar-cliente-config";

        var entidad = new ParametrizacionVentana
        {
            IdParametrizacionVentana = idParam,
            IdComponenteUI = idComponente,
            UrlJson = urlJson,
            Tipo = TipoParametrizacionVentana.Formulario,
            CodigoConfiguracion = codigo
        };

        Assert.Equal(idParam, entidad.IdParametrizacionVentana);
        Assert.Equal(idComponente, entidad.IdComponenteUI);
        Assert.Equal(urlJson, entidad.UrlJson);
        Assert.Equal(TipoParametrizacionVentana.Formulario, entidad.Tipo);
        Assert.Equal(codigo, entidad.CodigoConfiguracion);
    }

    [Fact]
    public void ParametrizacionVentana_ValoresPorDefecto_DeberianSerGenericYStringEmpty()
    {
        var entidad = new ParametrizacionVentana();

        Assert.Equal(TipoParametrizacionVentana.Generic, entidad.Tipo);
        Assert.Equal(string.Empty, entidad.UrlJson);
        Assert.Equal(string.Empty, entidad.CodigoConfiguracion);
    }
}
