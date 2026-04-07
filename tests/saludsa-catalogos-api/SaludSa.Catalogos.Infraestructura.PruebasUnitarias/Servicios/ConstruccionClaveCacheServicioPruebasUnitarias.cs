using SaludSa.Catalogos.Infraestructura.Servicios;

namespace SaludSa.Catalogos.Infraestructura.PruebasUnitarias.Servicios;

public class ConstruccionClaveCacheServicioPruebasUnitarias
{
    private readonly ConstruccionClaveCacheServicio _servicio = new();

    [Fact]
    public void Construir_SinParametros_DeberiaRetornarClaveSimple()
    {
        var clave = _servicio.Construir("empresas", new Dictionary<string, string>());

        Assert.Equal("affinity:catalogos:empresas", clave);
    }

    [Fact]
    public void Construir_ConParametros_DeberiaOrdenarClavesAlfabeticamente()
    {
        var parametros = new Dictionary<string, string>
        {
            ["zeta"] = "1",
            ["alfa"] = "dos",
        };

        var clave = _servicio.Construir("planes", parametros);

        Assert.Equal("affinity:catalogos:planes:alfa=dos&zeta=1", clave);
    }

    [Fact]
    public void Construir_ConUnParametro_DeberiaIncluirPrefijoAffinity()
    {
        var clave = _servicio.Construir(
            "productos",
            new Dictionary<string, string> { ["sponsor_id"] = "9" });

        Assert.Equal("affinity:catalogos:productos:sponsor_id=9", clave);
    }
}
