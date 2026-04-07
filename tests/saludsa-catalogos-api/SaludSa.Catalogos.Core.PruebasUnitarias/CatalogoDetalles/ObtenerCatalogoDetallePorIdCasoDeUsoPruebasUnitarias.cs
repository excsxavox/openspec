using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.CatalogoDetalles;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerCatalogoDetallePorIdCasoDeUso"/>.
/// </summary>
public class ObtenerCatalogoDetallePorIdCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_ConRepositorioNulo_DeberiaLanzarArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ObtenerCatalogoDetallePorIdCasoDeUso(null!));
    }

    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        var casoDeUso = new ObtenerCatalogoDetallePorIdCasoDeUso(mockRepo.Object);
        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConDetalleNoEncontrado_DeberiaRetornarExitoConValorNulo()
    {
        var id = Guid.NewGuid();
        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        mockRepo.Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((CatalogoDetalle?)null);

        var casoDeUso = new ObtenerCatalogoDetallePorIdCasoDeUso(mockRepo.Object);
        var resultado = await casoDeUso.EjecutarAsync(id);

        Assert.True(resultado.EsExitoso);
        Assert.Null(resultado.Valor);
    }

    [Fact]
    public async Task EjecutarAsync_ConDetalleExistente_DeberiaMapearDto()
    {
        var catalogo = new Catalogo(null, "CAT01", "Maestro", "user");
        var datos = new CatalogoDetalle.DatosCatalogoDetalle(
            catalogo.IdCatalogos, "D1", "Valor D1", 1, null, "user", "AFF1", "{\"a\":1}");
        var detalle = new CatalogoDetalle(datos) { Catalogo = catalogo };

        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        mockRepo.Setup(r => r.ObtenerPorIdAsync(detalle.IdCatalogoDetalles, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detalle);

        var casoDeUso = new ObtenerCatalogoDetallePorIdCasoDeUso(mockRepo.Object);
        var resultado = await casoDeUso.EjecutarAsync(detalle.IdCatalogoDetalles);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(detalle.IdCatalogoDetalles, resultado.Valor.IdCatalogoDetalles);
        Assert.Equal(detalle.IdCatalogos, resultado.Valor.IdCatalogos);
        Assert.Equal("D1", resultado.Valor.Codigo);
        Assert.Equal("Valor D1", resultado.Valor.Valor);
        Assert.Equal(1, resultado.Valor.Orden);
        Assert.Equal("CAT01", resultado.Valor.CodigoCatalogo);
        Assert.Equal("AFF1", resultado.Valor.CodigoAffinity);
        Assert.Equal("{\"a\":1}", resultado.Valor.JsonAffinity);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaPasarCancellationTokenAlRepositorio()
    {
        var id = Guid.NewGuid();
        using var cts = new CancellationTokenSource();
        var token = cts.Token;
        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        mockRepo.Setup(r => r.ObtenerPorIdAsync(id, token)).ReturnsAsync((CatalogoDetalle?)null);

        var casoDeUso = new ObtenerCatalogoDetallePorIdCasoDeUso(mockRepo.Object);
        await casoDeUso.EjecutarAsync(id, token);

        mockRepo.Verify(r => r.ObtenerPorIdAsync(id, token), Times.Once);
    }
}
