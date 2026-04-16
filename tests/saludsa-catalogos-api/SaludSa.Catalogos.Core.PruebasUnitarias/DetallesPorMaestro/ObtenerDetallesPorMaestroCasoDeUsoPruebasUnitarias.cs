using AutoMapper;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.DetallesPorMaestro;

/// <summary>
/// Pruebas unitarias para ObtenerDetallesPorMaestroCasoDeUso.
/// </summary>
public class ObtenerDetallesPorMaestroCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ObtenerDetallesPorMaestroCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConDetalles_DeberiaRetornarExito()
    {
        var idCatalogos = Guid.NewGuid();
        var datos = new CatalogoDetalle.DatosCatalogoDetalle(idCatalogos, "D1", "Valor 1", 0, null, "user");
        var detalle = new CatalogoDetalle(datos);
        var dto = new CatalogoDetalleDto
        {
            IdCatalogoDetalles = detalle.IdCatalogoDetalles,
            IdCatalogos = idCatalogos,
            Codigo = "D1",
            Valor = "Valor 1",
            Orden = 0
        };

        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerActivosPorCatalogoAsync(idCatalogos, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { detalle });
        mockMapper.Setup(m => m.Map<List<CatalogoDetalleDto>>(It.IsAny<IEnumerable<CatalogoDetalle>>()))
            .Returns(new List<CatalogoDetalleDto> { dto });

        var casoDeUso = new ObtenerDetallesPorMaestroCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(idCatalogos);

        Assert.True(resultado.EsExitoso);
        Assert.Single(resultado.Valor!);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFalloYRegistrarError()
    {
        var idCatalogos = Guid.NewGuid();
        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerActivosPorCatalogoAsync(idCatalogos, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error repo"));

        var casoDeUso = new ObtenerDetallesPorMaestroCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(idCatalogos);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error repo", resultado.Error ?? "", StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("detalles del catalogo", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["IdCatalogos"] == idCatalogos.ToString())),
            Times.Once);
    }
}
