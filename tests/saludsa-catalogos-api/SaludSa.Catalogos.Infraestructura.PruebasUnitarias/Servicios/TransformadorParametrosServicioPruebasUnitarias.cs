using SaludSa.Catalogos.Infraestructura.Servicios;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;

namespace SaludSa.Catalogos.Infraestructura.PruebasUnitarias.Servicios;

public class TransformadorParametrosServicioPruebasUnitarias
{
    private readonly TransformadorParametrosServicio _servicio = new();

    [Fact]
    public void Transformar_SinParametrosOriginales_DeberiaRetornarDiccionarioVacio()
    {
        var config = new CatalogoConfig { EnviarComo = "sponsor_id" };

        var resultado = _servicio.Transformar(new Dictionary<string, string>(), config);

        Assert.Empty(resultado);
    }

    [Fact]
    public void Transformar_ConListaParametrosYClaveCoincidente_DeberiaMantenerNombreAffinity()
    {
        var config = new CatalogoConfig
        {
            Parametros =
            [
                new ParametroConfig { EnviarComo = "sponsor_id", UsarDataDe = "empresas", ExtraerPropiedad = "id" },
            ],
        };
        var originales = new Dictionary<string, string> { ["sponsor_id"] = "42" };

        var resultado = _servicio.Transformar(originales, config);

        Assert.Single(resultado);
        Assert.Equal("42", resultado["sponsor_id"]);
    }

    [Fact]
    public void Transformar_ConParam1_DeberiaMapearAlPrimerParametroConfigurado()
    {
        var config = new CatalogoConfig
        {
            Parametros =
            [
                new ParametroConfig { EnviarComo = "province_id", UsarDataDe = "provincias" },
                new ParametroConfig { EnviarComo = "city_id", UsarDataDe = "ciudades" },
            ],
        };
        var originales = new Dictionary<string, string> { ["param1"] = "7" };

        var resultado = _servicio.Transformar(originales, config);

        Assert.Single(resultado);
        Assert.Equal("7", resultado["province_id"]);
    }

    [Fact]
    public void Transformar_ConParametroSinMatchEnLista_DeberiaUsarIndiceOPasarTalCual()
    {
        var config = new CatalogoConfig
        {
            Parametros =
            [
                new ParametroConfig { EnviarComo = "a", UsarDataDe = "x" },
            ],
        };
        var originales = new Dictionary<string, string> { ["desconocido"] = "z" };

        var resultado = _servicio.Transformar(originales, config);

        Assert.Single(resultado);
        Assert.Equal("z", resultado["desconocido"]);
    }

    [Fact]
    public void Transformar_Legacy_IdGenerico_DeberiaMapearAEnviarComo()
    {
        var config = new CatalogoConfig { EnviarComo = "sponsor_id", UsarDataDe = "empresas" };

        var resultado = _servicio.Transformar(
            new Dictionary<string, string> { ["id"] = "99" },
            config);

        Assert.Single(resultado);
        Assert.Equal("99", resultado["sponsor_id"]);
    }

    [Fact]
    public void Transformar_Legacy_MismaClaveQueEnviarComo_DeberiaUsarAffinity()
    {
        var config = new CatalogoConfig { EnviarComo = "company_id" };

        var resultado = _servicio.Transformar(
            new Dictionary<string, string> { ["company_id"] = "1" },
            config);

        Assert.Single(resultado);
        Assert.Equal("1", resultado["company_id"]);
    }

    [Fact]
    public void Transformar_Legacy_EnviarComoVacio_DeberiaPasarClavesOriginales()
    {
        var config = new CatalogoConfig { EnviarComo = string.Empty };

        var resultado = _servicio.Transformar(
            new Dictionary<string, string> { ["clave"] = "valor" },
            config);

        Assert.Single(resultado);
        Assert.Equal("valor", resultado["clave"]);
    }

    [Fact]
    public void Transformar_Legacy_IdProvinciaDescriptivo_DeberiaMapearAId()
    {
        var config = new CatalogoConfig { UsarDataDe = "provincias", EnviarComo = "id" };

        var resultado = _servicio.Transformar(
            new Dictionary<string, string> { ["idProvincia"] = "15" },
            config);

        Assert.Single(resultado);
        Assert.Equal("15", resultado["id"]);
    }

    [Fact]
    public void Transformar_Legacy_EmpresasYCompanyId_DeberiaEsperarIdSponsor()
    {
        var config = new CatalogoConfig { UsarDataDe = "empresas", EnviarComo = "company_id" };

        var resultado = _servicio.Transformar(
            new Dictionary<string, string> { ["idSponsor"] = "3" },
            config);

        Assert.Single(resultado);
        Assert.Equal("3", resultado["company_id"]);
    }

    [Fact]
    public void Transformar_Legacy_OtroCatalogoYCompanyId_DeberiaEsperarIdEmpresa()
    {
        var config = new CatalogoConfig { UsarDataDe = "oficinas", EnviarComo = "company_id" };

        var resultado = _servicio.Transformar(
            new Dictionary<string, string> { ["idEmpresa"] = "8" },
            config);

        Assert.Single(resultado);
        Assert.Equal("8", resultado["company_id"]);
    }

    [Fact]
    public void Transformar_Legacy_SponsorEnEnviarComo_DeberiaEsperarIdSponsor()
    {
        var config = new CatalogoConfig { UsarDataDe = "empresas", EnviarComo = "sponsor_id" };

        var resultado = _servicio.Transformar(
            new Dictionary<string, string> { ["idSponsor"] = "2" },
            config);

        Assert.Single(resultado);
        Assert.Equal("2", resultado["sponsor_id"]);
    }
}
