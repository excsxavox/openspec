using Moq;
using SaludSa.Menu.Core.Aplicacion.Servicios;
using SaludSa.Menu.Core.Dominio.ConfiguracionVenta;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.PruebasUnitarias.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerParametrizacionVentanaServicio"/>.
/// </summary>
public class ObtenerParametrizacionVentanaServicioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerParametrizacionVentanaServicio(null!));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerUrlJsonAsync_CuandoRepositorioDevuelveParametrizacion_DeberiaRetornarUrl()
    {
        var idComponente = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        const string codigo = "consultar-cliente-config";
        const string urlEsperada = "https://storage.blob.core.windows.net/container/config.json";

        var parametrizacion = new ParametrizacionVentana
        {
            IdParametrizacionVentana = Guid.NewGuid(),
            IdComponenteUI = idComponente,
            CodigoConfiguracion = codigo,
            UrlJson = urlEsperada
        };
        EstablecerIdCompania(parametrizacion, idCompania);

        var mockRepo = new Mock<IParametrizacionVentanaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerPorComponenteCompaniaCodigoAsync(
                idComponente,
                idCompania,
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(parametrizacion);

        var sut = new ObtenerParametrizacionVentanaServicio(mockRepo.Object);

        var resultado = await sut.ObtenerUrlJsonAsync(idComponente, idCompania, codigo);

        Assert.Equal(urlEsperada, resultado);
        mockRepo.Verify(
            r => r.ObtenerPorComponenteCompaniaCodigoAsync(
                idComponente,
                idCompania,
                codigo,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerUrlJsonAsync_CuandoNoHayParaCompaniaYHayGlobal_DeberiaRetornarFallbackGlobal()
    {
        var idComponente = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        const string codigo = "datos-bien";
        const string urlGlobal = "https://storage.blob.core.windows.net/global/config.json";

        var parametrizacionGlobal = new ParametrizacionVentana
        {
            IdParametrizacionVentana = Guid.NewGuid(),
            IdComponenteUI = idComponente,
            CodigoConfiguracion = codigo,
            UrlJson = urlGlobal
        };
        EstablecerIdCompania(parametrizacionGlobal, Guid.Empty);

        var mockRepo = new Mock<IParametrizacionVentanaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerPorComponenteCompaniaCodigoAsync(
                idComponente,
                idCompania,
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ParametrizacionVentana?)null);
        mockRepo
            .Setup(r => r.ObtenerPorComponenteCompaniaCodigoAsync(
                idComponente,
                Guid.Empty,
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(parametrizacionGlobal);

        var sut = new ObtenerParametrizacionVentanaServicio(mockRepo.Object);

        var resultado = await sut.ObtenerUrlJsonAsync(idComponente, idCompania, codigo);

        Assert.Equal(urlGlobal, resultado);
        mockRepo.Verify(
            r => r.ObtenerPorComponenteCompaniaCodigoAsync(
                idComponente,
                Guid.Empty,
                codigo,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerUrlJsonAsync_CuandoNoHayParametrizacion_DeberiaRetornarNull()
    {
        var idComponente = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        const string codigo = "inexistente";

        var mockRepo = new Mock<IParametrizacionVentanaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerPorComponenteCompaniaCodigoAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ParametrizacionVentana?)null);

        var sut = new ObtenerParametrizacionVentanaServicio(mockRepo.Object);

        var resultado = await sut.ObtenerUrlJsonAsync(idComponente, idCompania, codigo);

        Assert.Null(resultado);
    }

    private static void EstablecerIdCompania(ParametrizacionVentana entidad, Guid idCompania)
    {
        var prop = typeof(ParametrizacionVentana).BaseType!
            .GetProperty("IdCompania", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        prop!.SetValue(entidad, idCompania);
    }
}
