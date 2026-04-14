using AutoMapper;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.DetallesPorCodigoMaestro;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerDetallesPorCodigoMaestroCasoDeUso"/>.
/// </summary>
public class ObtenerDetallesPorCodigoMaestroCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ObtenerDetallesPorCodigoMaestroCasoDeUso(
            mockCat.Object, mockDet.Object, mockMapper.Object, mockLogger.Object);
        Assert.NotNull(casoDeUso);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EjecutarAsync_ConCodigoInvalido_DeberiaRetornarFallo(string? codigo)
    {
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ObtenerDetallesPorCodigoMaestroCasoDeUso(
            mockCat.Object, mockDet.Object, mockMapper.Object, mockLogger.Object);

        var request = new ObtenerDetallesPorCodigoMaestroRequest(codigo!);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsFallido);
        Assert.Contains("obligatorio", resultado.Error, StringComparison.OrdinalIgnoreCase);
        mockCat.Verify(
            r => r.ObtenerPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConMaestroNoEncontrado_DeberiaRetornarFallo()
    {
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorCodigoAsync("NADA", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Catalogo?)null);

        var casoDeUso = new ObtenerDetallesPorCodigoMaestroCasoDeUso(
            mockCat.Object, mockDet.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(new ObtenerDetallesPorCodigoMaestroRequest("NADA"));

        Assert.True(resultado.EsFallido);
        Assert.Contains("NADA", resultado.Error, StringComparison.Ordinal);
        Assert.Contains("No se encontró", resultado.Error, StringComparison.Ordinal);
        mockDet.Verify(
            r => r.ObtenerActivosPorCatalogoAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConMaestroYDetalles_DeberiaRetornarExitoYMapear()
    {
        var maestro = new Entidades.Catalogo(null, "M1", "Maestro", "user");
        var datos = new CatalogoDetalle.DatosCatalogoDetalle(maestro.IdCatalogos, "D1", "V1", 0, null, "user");
        var detalle = new CatalogoDetalle(datos);
        var dtos = new List<CatalogoDetalleDto>
        {
            new() { Codigo = "D1", Valor = "V1" }
        };

        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorCodigoAsync("M1", null, It.IsAny<CancellationToken>())).ReturnsAsync(maestro);
        mockDet.Setup(r => r.ObtenerActivosPorCatalogoAsync(maestro.IdCatalogos, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { detalle });
        mockMapper.Setup(m => m.Map<List<CatalogoDetalleDto>>(It.IsAny<IEnumerable<CatalogoDetalle>>())).Returns(dtos);

        var casoDeUso = new ObtenerDetallesPorCodigoMaestroCasoDeUso(
            mockCat.Object, mockDet.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(new ObtenerDetallesPorCodigoMaestroRequest("M1"));

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Single(resultado.Valor);
        Assert.Equal("D1", resultado.Valor[0].Codigo);
    }

    [Fact]
    public async Task EjecutarAsync_ConCodigoConEspacios_DeberiaTrimearYConsultar()
    {
        var maestro = new Entidades.Catalogo(null, "TRIM", "M", "user");
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorCodigoAsync("TRIM", null, It.IsAny<CancellationToken>())).ReturnsAsync(maestro);
        mockDet.Setup(r => r.ObtenerActivosPorCatalogoAsync(maestro.IdCatalogos, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CatalogoDetalle>());
        mockMapper.Setup(m => m.Map<List<CatalogoDetalleDto>>(It.IsAny<IEnumerable<CatalogoDetalle>>()))
            .Returns(new List<CatalogoDetalleDto>());

        var casoDeUso = new ObtenerDetallesPorCodigoMaestroCasoDeUso(
            mockCat.Object, mockDet.Object, mockMapper.Object, mockLogger.Object);
        await casoDeUso.EjecutarAsync(new ObtenerDetallesPorCodigoMaestroRequest("  TRIM  "));

        mockCat.Verify(r => r.ObtenerPorCodigoAsync("TRIM", null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompania_DeberiaPasarloAlRepositorio()
    {
        var idCompania = Guid.NewGuid();
        var maestro = new Entidades.Catalogo(idCompania, "C", "V", "user");
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorCodigoAsync("C", idCompania, It.IsAny<CancellationToken>())).ReturnsAsync(maestro);
        mockDet.Setup(r => r.ObtenerActivosPorCatalogoAsync(maestro.IdCatalogos, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CatalogoDetalle>());
        mockMapper.Setup(m => m.Map<List<CatalogoDetalleDto>>(It.IsAny<IEnumerable<CatalogoDetalle>>()))
            .Returns(new List<CatalogoDetalleDto>());

        var casoDeUso = new ObtenerDetallesPorCodigoMaestroCasoDeUso(
            mockCat.Object, mockDet.Object, mockMapper.Object, mockLogger.Object);
        await casoDeUso.EjecutarAsync(new ObtenerDetallesPorCodigoMaestroRequest("C", idCompania));

        mockCat.Verify(r => r.ObtenerPorCodigoAsync("C", idCompania, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFalloYRegistrarError()
    {
        var mockCat = new Mock<ICatalogoRepositorio>();
        var mockDet = new Mock<ICatalogoDetalleRepositorio>();
        var mockMapper = new Mock<IMapper>();
        var mockLogger = new Mock<ILoggerPort>();
        mockCat.Setup(r => r.ObtenerPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo red"));

        var casoDeUso = new ObtenerDetallesPorCodigoMaestroCasoDeUso(
            mockCat.Object, mockDet.Object, mockMapper.Object, mockLogger.Object);
        var resultado = await casoDeUso.EjecutarAsync(new ObtenerDetallesPorCodigoMaestroRequest("X"));

        Assert.True(resultado.EsFallido);
        Assert.Contains("fallo red", resultado.Error, StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("código", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["Codigo"] == "X")),
            Times.Once);
    }
}
