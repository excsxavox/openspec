using AutoMapper;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Catalogos;

/// <summary>
/// Pruebas unitarias para ObtenerTodosCatalogosCasoDeUso.
/// </summary>
public class ObtenerTodosCatalogosCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ObtenerTodosCatalogosCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConCatalogosEnRepositorio_DeberiaRetornarExito()
    {
        var catalogos = new List<Catalogo>
        {
            new Catalogo(null, "C1", "V1", "user1"),
            new Catalogo(null, "C2", "V2", "user1")
        };
        var dtos = new List<CatalogoDto>
        {
            new CatalogoDto { IdCatalogos = catalogos[0].IdCatalogos, Codigo = "C1", Valor = "V1", Activo = true, UsuarioCreacion = "user1", FechaCreacion = DateTime.UtcNow },
            new CatalogoDto { IdCatalogos = catalogos[1].IdCatalogos, Codigo = "C2", Valor = "V2", Activo = true, UsuarioCreacion = "user1", FechaCreacion = DateTime.UtcNow }
        };
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();

        mockRepo.Setup(r => r.ObtenerActivosAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogos);
        mockMapper.Setup(m => m.Map<List<CatalogoDto>>(It.IsAny<IEnumerable<Catalogo>>())).Returns(dtos);

        var casoDeUso = new ObtenerTodosCatalogosCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(null);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Catalogos);
        Assert.Equal(2, resultado.Catalogos.Count);
        Assert.Equal(200, resultado.CodigoHttp);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompania_DeberiaPasarloAlRepositorio()
    {
        var idCompania = Guid.NewGuid();
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();

        mockRepo.Setup(r => r.ObtenerActivosAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Catalogo>());
        mockMapper.Setup(m => m.Map<List<CatalogoDto>>(It.IsAny<IEnumerable<Catalogo>>())).Returns(new List<CatalogoDto>());

        var casoDeUso = new ObtenerTodosCatalogosCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(idCompania);

        Assert.True(resultado.Exitoso);
        mockRepo.Verify(r => r.ObtenerActivosAsync(idCompania, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarError500()
    {
        var mockRepo = new Mock<ICatalogoRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();

        mockRepo.Setup(r => r.ObtenerActivosAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de BD"));

        var casoDeUso = new ObtenerTodosCatalogosCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(null);

        Assert.False(resultado.Exitoso);
        Assert.Equal(500, resultado.CodigoHttp);
        Assert.Equal("ERROR_INTERNO", resultado.CodigoError);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("obtener catálogos", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
