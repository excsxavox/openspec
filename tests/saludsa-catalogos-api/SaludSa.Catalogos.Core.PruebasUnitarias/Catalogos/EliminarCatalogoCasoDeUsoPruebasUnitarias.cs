using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Catalogos;

/// <summary>
/// Pruebas unitarias para EliminarCatalogoCasoDeUso.
/// </summary>
public class EliminarCatalogoCasoDeUsoPruebasUnitarias
{
    [Fact]
    public async Task EjecutarAsync_ConCatalogoNoEncontrado_DeberiaRetornarFallo()
    {
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var id = Guid.NewGuid();
        mockRepo.Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((Entidades.Catalogo?)null);
        var casoDeUso = new EliminarCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(id, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("no encontrado", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConCatalogoExistente_DeberiaDesactivarYRetornarExito()
    {
        var catalogo = new Entidades.Catalogo(null, "C", "V", "user");
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerPorIdAsync(catalogo.IdCatalogos, It.IsAny<CancellationToken>())).ReturnsAsync(catalogo);
        mockRepo.Setup(r => r.ActualizarAsync(It.IsAny<Entidades.Catalogo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Catalogo c, CancellationToken _) => c);
        var casoDeUso = new EliminarCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(catalogo.IdCatalogos, "user");

        Assert.True(resultado.EsExitoso);
        Assert.True(resultado.Valor);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionAlPersistir_DeberiaRetornarFalloYRegistrarError()
    {
        var catalogo = new Entidades.Catalogo(null, "C", "V", "user");
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerPorIdAsync(catalogo.IdCatalogos, It.IsAny<CancellationToken>())).ReturnsAsync(catalogo);
        mockRepo.Setup(r => r.ActualizarAsync(It.IsAny<Entidades.Catalogo>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo al guardar"));
        var casoDeUso = new EliminarCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);

        var resultado = await casoDeUso.EjecutarAsync(catalogo.IdCatalogos, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("fallo al guardar", resultado.Error, StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("eliminar catálogo", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["Id"] == catalogo.IdCatalogos.ToString())),
            Times.Once);
    }
}
