using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Catalogos;

/// <summary>
/// Pruebas unitarias para ActualizarCatalogoCasoDeUso.
/// </summary>
public class ActualizarCatalogoCasoDeUsoPruebasUnitarias
{
    [Fact]
    public async Task EjecutarAsync_ConCatalogoNoEncontrado_DeberiaRetornarFallo()
    {
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var id = Guid.NewGuid();
        mockRepo.Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((Entidades.Catalogo?)null);
        var casoDeUso = new ActualizarCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);
        var dto = new ActualizarCatalogoDto { IdCatalogos = id, Valor = "V2" };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("no encontrado", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConValorNuevo_DeberiaActualizarYRetornarExito()
    {
        var catalogo = new Entidades.Catalogo(null, "C", "V1", "user");
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerPorIdAsync(catalogo.IdCatalogos, It.IsAny<CancellationToken>())).ReturnsAsync(catalogo);
        mockRepo.Setup(r => r.ActualizarAsync(It.IsAny<Entidades.Catalogo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Catalogo c, CancellationToken _) => c);
        var casoDeUso = new ActualizarCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);
        var dto = new ActualizarCatalogoDto { IdCatalogos = catalogo.IdCatalogos, Valor = "V2" };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user2");

        Assert.True(resultado.EsExitoso);
        Assert.Equal("V2", catalogo.Valor);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionAlPersistir_DeberiaRetornarFalloYRegistrarError()
    {
        var catalogo = new Entidades.Catalogo(null, "C", "V1", "user");
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerPorIdAsync(catalogo.IdCatalogos, It.IsAny<CancellationToken>())).ReturnsAsync(catalogo);
        mockRepo.Setup(r => r.ActualizarAsync(It.IsAny<Entidades.Catalogo>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo persistencia"));
        var casoDeUso = new ActualizarCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);
        var dto = new ActualizarCatalogoDto { IdCatalogos = catalogo.IdCatalogos, Valor = "V2" };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user2");

        Assert.True(resultado.EsFallido);
        Assert.Contains("fallo persistencia", resultado.Error, StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("actualizar catálogo", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["Id"] == catalogo.IdCatalogos.ToString())),
            Times.Once);
    }
}
