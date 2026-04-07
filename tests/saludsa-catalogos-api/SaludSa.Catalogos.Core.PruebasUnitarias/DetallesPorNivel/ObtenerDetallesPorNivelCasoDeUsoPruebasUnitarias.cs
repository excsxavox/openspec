using AutoMapper;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.DetallesPorNivel;

/// <summary>
/// Pruebas unitarias para ObtenerDetallesPorNivelCasoDeUso.
/// </summary>
public class ObtenerDetallesPorNivelCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ObtenerDetallesPorNivelCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConPadreNull_DeberiaObtenerRaicesYRetornarExito()
    {
        var idCatalogos = Guid.NewGuid();
        var datos = new CatalogoDetalle.DatosCatalogoDetalle(idCatalogos, "R1", "Raíz 1", 0, null, "user");
        var detalle = new CatalogoDetalle(datos);
        var dto = new CatalogoDetalleDto
        {
            IdCatalogoDetalles = detalle.IdCatalogoDetalles,
            IdCatalogos = idCatalogos,
            Codigo = "R1",
            Valor = "Raíz 1",
            Orden = 0
        };

        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerPorPadreAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { detalle });
        mockMapper.Setup(m => m.Map<List<CatalogoDetalleDto>>(It.IsAny<IEnumerable<CatalogoDetalle>>()))
            .Returns(new List<CatalogoDetalleDto> { dto });

        var casoDeUso = new ObtenerDetallesPorNivelCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(idCatalogos, null);

        Assert.True(resultado.EsExitoso);
        Assert.Single(resultado.Valor!);
    }

    [Fact]
    public async Task EjecutarAsync_ConPadre_DeberiaConsultarHijosYFiltrarPorIdCatalogos()
    {
        var idCatalogos = Guid.NewGuid();
        var idOtroCatalogo = Guid.NewGuid();
        var idPadre = Guid.NewGuid();
        var datosHijo = new CatalogoDetalle.DatosCatalogoDetalle(idCatalogos, "H1", "Hijo", 0, idPadre, "user");
        var datosOtroCat = new CatalogoDetalle.DatosCatalogoDetalle(idOtroCatalogo, "X", "Otro", 0, idPadre, "user");
        var hijo = new CatalogoDetalle(datosHijo);
        var otro = new CatalogoDetalle(datosOtroCat);
        var dto = new CatalogoDetalleDto
        {
            IdCatalogoDetalles = hijo.IdCatalogoDetalles,
            IdCatalogos = idCatalogos,
            Codigo = "H1",
            Valor = "Hijo",
            Orden = 0
        };

        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerPorPadreAsync(idPadre, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { hijo, otro });
        mockMapper.Setup(m => m.Map<List<CatalogoDetalleDto>>(It.Is<IEnumerable<CatalogoDetalle>>(e => e.Count() == 1)))
            .Returns(new List<CatalogoDetalleDto> { dto });

        var casoDeUso = new ObtenerDetallesPorNivelCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(idCatalogos, idPadre);

        Assert.True(resultado.EsExitoso);
        Assert.Single(resultado.Valor!);
        mockRepo.Verify(r => r.ObtenerPorPadreAsync(idPadre, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFalloYRegistrarError()
    {
        var idCatalogos = Guid.NewGuid();
        var idPadre = Guid.NewGuid();
        var mockRepo = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        mockRepo.Setup(r => r.ObtenerPorPadreAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error repo"));

        var casoDeUso = new ObtenerDetallesPorNivelCasoDeUso(mockRepo.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(idCatalogos, idPadre);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error repo", resultado.Error ?? "", StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("detalles del catalogo", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d =>
                    d["IdCatalogos"] == idCatalogos.ToString() && d["IdPadre"] == idPadre.ToString())),
            Times.Once);
    }
}
