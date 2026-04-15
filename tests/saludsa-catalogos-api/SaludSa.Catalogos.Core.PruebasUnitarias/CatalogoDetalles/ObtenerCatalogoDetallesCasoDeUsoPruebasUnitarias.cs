using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.CatalogoDetalles;

/// <summary>
/// Pruebas unitarias para ObtenerCatalogoDetallesCasoDeUso.
/// </summary>
public class ObtenerCatalogoDetallesCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ObtenerCatalogoDetallesCasoDeUso(mockCat.Object, mockDet.Object, mockLogger.Object);
        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConCatalogoNoEncontrado_DeberiaRetornarFallo()
    {
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorCodigoAsync("NOEXISTE", null, It.IsAny<CancellationToken>())).ReturnsAsync((Entidades.Catalogo?)null);

        var casoDeUso = new ObtenerCatalogoDetallesCasoDeUso(mockCat.Object, mockDet.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync("NOEXISTE", null);

        Assert.True(resultado.EsFallido);
        Assert.Contains("no encontrado", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConCatalogoYDetalles_DeberiaRetornarExito()
    {
        var catalogo = new Entidades.Catalogo(null, "COD01", "Valor Cat", "user");
        var detalleDatos = new CatalogoDetalle.DatosCatalogoDetalle(
            catalogo.IdCatalogos, "D1", "Valor D1", 0, null, "user");
        var detalle = new CatalogoDetalle(detalleDatos);

        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorCodigoAsync("COD01", null, It.IsAny<CancellationToken>())).ReturnsAsync(catalogo);
        mockDet.Setup(r => r.ObtenerActivosPorCatalogoAsync(catalogo.IdCatalogos, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { detalle });

        var casoDeUso = new ObtenerCatalogoDetallesCasoDeUso(mockCat.Object, mockDet.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync("COD01", null);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal("COD01", resultado.Valor.Catalogo.Codigo);
        Assert.Equal(1, resultado.Valor.TotalDetalles);
        Assert.Single(resultado.Valor.Detalles);
        mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("completo", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d => d["Codigo"] == "COD01" && d["Total"] == "1")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFalloYRegistrarError()
    {
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error BD"));

        var casoDeUso = new ObtenerCatalogoDetallesCasoDeUso(mockCat.Object, mockDet.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync("X", null);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error BD", resultado.Error, StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("catálogo completo", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["Codigo"] == "X")),
            Times.Once);
    }
}
