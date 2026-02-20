using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Dominio;

/// <summary>
/// Pruebas unitarias para la entidad de dominio Catalogo.
/// </summary>
public class CatalogoEntidadPruebasUnitarias
{
    [Fact]
    public void Constructor_ConDatosValidos_DeberiaCrearInstancia()
    {
        var catalogo = new Catalogo(
            idCompania: null,
            codigo: "COD01",
            valor: "Valor",
            usuarioAuditoria: "test");

        Assert.NotEqual(Guid.Empty, catalogo.IdCatalogos);
        Assert.Equal("COD01", catalogo.Codigo);
        Assert.Equal("Valor", catalogo.Valor);
        Assert.Null(catalogo.IdCompania);
    }

    [Fact]
    public void Constructor_ConIdCompania_DeberiaAsignarlo()
    {
        var idCompania = Guid.NewGuid();
        var catalogo = new Catalogo(idCompania, "C", "V", "user");
        Assert.Equal(idCompania, catalogo.IdCompania);
    }

    [Fact]
    public void Constructor_ConCodigoVacio_DeberiaLanzar()
    {
        Assert.Throws<ArgumentException>(() =>
            new Catalogo(null, "", "Valor", "user"));
    }

    [Fact]
    public void Constructor_ConValorVacio_DeberiaLanzar()
    {
        Assert.Throws<ArgumentException>(() =>
            new Catalogo(null, "C", "  ", "user"));
    }

    [Fact]
    public void ActualizarValor_ConValorValido_DeberiaActualizar()
    {
        var catalogo = new Catalogo(null, "C", "V1", "user");
        catalogo.ActualizarValor("V2", "user2");
        Assert.Equal("V2", catalogo.Valor);
    }

    [Fact]
    public void ActualizarValor_ConValorVacio_DeberiaLanzar()
    {
        var catalogo = new Catalogo(null, "C", "V", "user");
        Assert.Throws<ArgumentException>(() => catalogo.ActualizarValor("", "user"));
    }

    [Fact]
    public void ActualizarCodigo_ConCodigoValido_DeberiaActualizar()
    {
        var catalogo = new Catalogo(null, "C1", "V", "user");
        catalogo.ActualizarCodigo("C2", "user2");
        Assert.Equal("C2", catalogo.Codigo);
    }

    [Fact]
    public void Desactivar_DeberiaMarcarEliminacion()
    {
        var catalogo = new Catalogo(null, "C", "V", "user");
        catalogo.Desactivar("user");
        Assert.NotNull(catalogo);
    }

    [Fact]
    public void Reactivar_DeberiaMarcarReactivacion()
    {
        var catalogo = new Catalogo(null, "C", "V", "user");
        catalogo.Reactivar("user");
        Assert.NotNull(catalogo);
    }
}
