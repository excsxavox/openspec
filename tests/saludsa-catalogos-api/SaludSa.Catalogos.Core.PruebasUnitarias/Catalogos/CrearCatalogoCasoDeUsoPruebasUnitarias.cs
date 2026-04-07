using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Catalogos;

/// <summary>
/// Pruebas unitarias para CrearCatalogoCasoDeUso.
/// </summary>
public class CrearCatalogoCasoDeUsoPruebasUnitarias
{
    [Fact]
    public async Task EjecutarAsync_ConCodigoVacio_DeberiaRetornarFallo()
    {
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new CrearCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);
        var dto = new CrearCatalogoDto { Codigo = "", Valor = "V" };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("código", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConValorVacio_DeberiaRetornarFallo()
    {
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new CrearCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);
        var dto = new CrearCatalogoDto { Codigo = "C", Valor = "  " };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("valor", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConCodigoExistente_DeberiaRetornarFallo()
    {
        var existente = new Entidades.Catalogo(null, "C1", "V", "user");
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerPorCodigoAsync("C1", null, It.IsAny<CancellationToken>())).ReturnsAsync(existente);
        var casoDeUso = new CrearCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);
        var dto = new CrearCatalogoDto { Codigo = "C1", Valor = "V2" };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Ya existe", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaCrearYRetornarExito()
    {
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerPorCodigoAsync("NUEVO", null, It.IsAny<CancellationToken>())).ReturnsAsync((Entidades.Catalogo?)null);
        Entidades.Catalogo? creado = null;
        mockRepo.Setup(r => r.CrearAsync(It.IsAny<Entidades.Catalogo>(), It.IsAny<CancellationToken>()))
            .Callback<Entidades.Catalogo, CancellationToken>((c, _) => creado = c)
            .ReturnsAsync((Entidades.Catalogo c, CancellationToken _) => c!);
        var casoDeUso = new CrearCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);
        var dto = new CrearCatalogoDto { Codigo = "NUEVO", Valor = "Valor" };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal("NUEVO", resultado.Valor.Codigo);
        Assert.NotNull(creado);
        Assert.Equal("NUEVO", creado!.Codigo);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionAlCrear_DeberiaRetornarFalloYRegistrarError()
    {
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerPorCodigoAsync("NUEVO", null, It.IsAny<CancellationToken>())).ReturnsAsync((Entidades.Catalogo?)null);
        mockRepo.Setup(r => r.CrearAsync(It.IsAny<Entidades.Catalogo>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("violación única"));
        var casoDeUso = new CrearCatalogoCasoDeUso(mockRepo.Object, mockLogger.Object);
        var dto = new CrearCatalogoDto { Codigo = "NUEVO", Valor = "Valor" };

        var resultado = await casoDeUso.EjecutarAsync(dto, "user");

        Assert.True(resultado.EsFallido);
        Assert.Contains("violación única", resultado.Error, StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("crear catálogo", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["Codigo"] == "NUEVO")),
            Times.Once);
    }
}
