using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Catalogos;

/// <summary>
/// Pruebas unitarias para CrearCatalogoDetalleCasoDeUso.
/// </summary>
public class CrearCatalogoDetalleCasoDeUsoPruebasUnitarias
{
    [Fact]
    public async Task EjecutarAsync_ConCodigoVacio_DeberiaRetornarFallo()
    {
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new CrearCatalogoDetalleCasoDeUso(mockDet.Object, mockCat.Object, mockLogger.Object);
        var dto = new CrearCatalogoDetalleDto { IdCatalogos = Guid.NewGuid(), Codigo = "", Valor = "V", Orden = 0 };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("codigo", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConValorVacio_DeberiaRetornarFallo()
    {
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new CrearCatalogoDetalleCasoDeUso(mockDet.Object, mockCat.Object, mockLogger.Object);
        var dto = new CrearCatalogoDetalleDto { IdCatalogos = Guid.NewGuid(), Codigo = "D1", Valor = "   ", Orden = 0 };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("valor", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConCatalogoInexistente_DeberiaRetornarFallo()
    {
        var idCat = Guid.NewGuid();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorIdAsync(idCat, It.IsAny<CancellationToken>())).ReturnsAsync((Entidades.Catalogo?)null);
        var casoDeUso = new CrearCatalogoDetalleCasoDeUso(mockDet.Object, mockCat.Object, mockLogger.Object);
        var dto = new CrearCatalogoDetalleDto { IdCatalogos = idCat, Codigo = "D1", Valor = "V", Orden = 0 };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("no existe", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaCrearYRetornarExito()
    {
        var catalogo = new Entidades.Catalogo(null, "C", "V", "user");
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorIdAsync(catalogo.IdCatalogos, It.IsAny<CancellationToken>())).ReturnsAsync(catalogo);
        Entidades.CatalogoDetalle? creado = null;
        mockDet.Setup(r => r.CrearAsync(It.IsAny<Entidades.CatalogoDetalle>(), It.IsAny<CancellationToken>()))
            .Callback<Entidades.CatalogoDetalle, CancellationToken>((d, _) => creado = d)
            .ReturnsAsync((Entidades.CatalogoDetalle d, CancellationToken _) => d);
        var casoDeUso = new CrearCatalogoDetalleCasoDeUso(mockDet.Object, mockCat.Object, mockLogger.Object);
        var dto = new CrearCatalogoDetalleDto { IdCatalogos = catalogo.IdCatalogos, Codigo = "D1", Valor = "Valor", Orden = 1 };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal("D1", resultado.Valor.Codigo);
        Assert.NotNull(creado);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionAlCrear_DeberiaRetornarFalloYRegistrarError()
    {
        var catalogo = new Entidades.Catalogo(null, "C", "V", "user");
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorIdAsync(catalogo.IdCatalogos, It.IsAny<CancellationToken>())).ReturnsAsync(catalogo);
        mockDet.Setup(r => r.CrearAsync(It.IsAny<Entidades.CatalogoDetalle>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("error insert"));
        var casoDeUso = new CrearCatalogoDetalleCasoDeUso(mockDet.Object, mockCat.Object, mockLogger.Object);
        var dto = new CrearCatalogoDetalleDto { IdCatalogos = catalogo.IdCatalogos, Codigo = "D9", Valor = "Val", Orden = 0 };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("error insert", resultado.Error, StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("crear catalogo detalle", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["Codigo"] == "D9")),
            Times.Once);
    }
}
