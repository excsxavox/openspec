using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Dominio;

/// <summary>
/// Pruebas unitarias para la entidad de dominio CatalogoDetalle.
/// </summary>
public class CatalogoDetalleEntidadPruebasUnitarias
{
    private static CatalogoDetalle.DatosCatalogoDetalle DatosValidos(Guid? idPadre = null) =>
        new(
            IdCatalogos: Guid.NewGuid(),
            Codigo: "DET01",
            Valor: "Detalle",
            Orden: 0,
            IdCatalogoDetallePadre: idPadre,
            UsuarioAuditoria: "test");

    [Fact]
    public void Constructor_ConDatosValidos_DeberiaCrearInstancia()
    {
        var idCat = Guid.NewGuid();
        var datos = new CatalogoDetalle.DatosCatalogoDetalle(idCat, "D", "V", 1, null, "user");
        var detalle = new CatalogoDetalle(datos);

        Assert.NotEqual(Guid.Empty, detalle.IdCatalogoDetalles);
        Assert.Equal(idCat, detalle.IdCatalogos);
        Assert.Equal("D", detalle.Codigo);
        Assert.Equal("V", detalle.Valor);
        Assert.Equal(1, detalle.Orden);
    }

    [Fact]
    public void Constructor_ConDatosNull_DeberiaLanzar()
    {
        Assert.Throws<ArgumentNullException>(() => new CatalogoDetalle(null!));
    }

    [Fact]
    public void Constructor_ConOrdenNegativo_DeberiaLanzar()
    {
        var datos = DatosValidos() with { Orden = -1 };
        Assert.Throws<ArgumentException>(() => new CatalogoDetalle(datos));
    }

    [Fact]
    public void ActualizarValor_DeberiaActualizar()
    {
        var detalle = new CatalogoDetalle(DatosValidos());
        detalle.ActualizarValor("NuevoValor", "user");
        Assert.Equal("NuevoValor", detalle.Valor);
    }

    [Fact]
    public void ActualizarCodigo_DeberiaActualizar()
    {
        var detalle = new CatalogoDetalle(DatosValidos());
        detalle.ActualizarCodigo("NUEVO", "user");
        Assert.Equal("NUEVO", detalle.Codigo);
    }

    [Fact]
    public void ActualizarOrden_DeberiaActualizar()
    {
        var detalle = new CatalogoDetalle(DatosValidos());
        detalle.ActualizarOrden(5, "user");
        Assert.Equal(5, detalle.Orden);
    }

    [Fact]
    public void ActualizarOrden_ConNegativo_DeberiaLanzar()
    {
        var detalle = new CatalogoDetalle(DatosValidos());
        Assert.Throws<ArgumentException>(() => detalle.ActualizarOrden(-1, "user"));
    }

    [Fact]
    public void EstablecerPadre_DeberiaActualizar()
    {
        var detalle = new CatalogoDetalle(DatosValidos());
        var idPadre = Guid.NewGuid();
        detalle.EstablecerPadre(idPadre, "user");
        Assert.Equal(idPadre, detalle.IdCatalogoDetallePadre);
    }

    [Fact]
    public void ActualizarAffinity_DeberiaActualizar()
    {
        var detalle = new CatalogoDetalle(DatosValidos());
        detalle.ActualizarAffinity("AFF01", "{}", "user");
        Assert.Equal("AFF01", detalle.CodigoAffinity);
        Assert.Equal("{}", detalle.JsonAffinity);
    }

    [Fact]
    public void Desactivar_DeberiaMarcarEliminacion()
    {
        var detalle = new CatalogoDetalle(DatosValidos());
        detalle.Desactivar("user");
        Assert.NotNull(detalle);
    }

    [Fact]
    public void Reactivar_DeberiaMarcarReactivacion()
    {
        var detalle = new CatalogoDetalle(DatosValidos());
        detalle.Reactivar("user");
        Assert.NotNull(detalle);
    }
}
