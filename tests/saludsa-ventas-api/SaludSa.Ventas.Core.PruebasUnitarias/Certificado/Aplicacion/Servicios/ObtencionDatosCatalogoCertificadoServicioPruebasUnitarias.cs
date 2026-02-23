using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosCatalogoCertificadoServicio"/>.
/// </summary>
public class ObtencionDatosCatalogoCertificadoServicioPruebasUnitarias
{
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ObtencionDatosCatalogoCertificadoServicioPruebasUnitarias()
    {
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ObtencionDatosCatalogoCertificadoServicio CrearSut(
        IServicioCatalogos servicioCatalogos,
        ILoggerPort logger)
    {
        return new ObtencionDatosCatalogoCertificadoServicio(servicioCatalogos, logger);
    }

    [Fact]
    public void Constructor_ConParametroNull_DeberiaLanzarArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosCatalogoCertificadoServicio(null!, _mockLogger.Object));
        Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosCatalogoCertificadoServicio(_mockServicioCatalogos.Object, null!));
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCodigoVacio_DeberiaRetornarNull()
    {
        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);

        var resultado = await sut.ObtenerGuidTipoContactoAsync("", CancellationToken.None);
        Assert.Null(resultado);

        resultado = await sut.ObtenerGuidTipoContactoAsync("   ", CancellationToken.None);
        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCatalogoNull_DeberiaRetornarNull()
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);

        var resultado = await sut.ObtenerGuidTipoContactoAsync("CELULAR", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConVariableEncontrada_DeberiaRetornarGuid()
    {
        var idEsperado = Guid.NewGuid();
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "TIPO_CONTACTO",
                Variables =
                [
                    new CatalogoVariable
                    {
                        CodigoVariable = "CELULAR",
                        IdCatalogoDetalles = idEsperado,
                        EstaActiva = true,
                        Orden = 1
                    }
                ]
            });
        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);

        var resultado = await sut.ObtenerGuidTipoContactoAsync("CELULAR", CancellationToken.None);

        Assert.Equal(idEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConCodigoVacio_DeberiaRetornarNull()
    {
        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);

        var resultado = await sut.ObtenerNombreCiudadAsync(null, CancellationToken.None);
        Assert.Null(resultado);

        resultado = await sut.ObtenerNombreCiudadAsync("", CancellationToken.None);
        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConCatalogoVacio_DeberiaRetornarNull()
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto { Codigo = "ciudades", Variables = [] });
        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);

        var resultado = await sut.ObtenerNombreCiudadAsync("UIO", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConVariableEncontradaPorCodigo_DeberiaRetornarDescripcion()
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ciudades",
                Variables =
                [
                    new CatalogoVariable
                    {
                        CodigoVariable = "UIO",
                        Descripcion = "Quito",
                        EstaActiva = true
                    }
                ]
            });
        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);

        var resultado = await sut.ObtenerNombreCiudadAsync("UIO", CancellationToken.None);

        Assert.Equal("Quito", resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_CuandoServicioLanzaExcepcion_DeberiaRetornarNullYRegistrarError()
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error gRPC"));
        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);

        var resultado = await sut.ObtenerGuidTipoContactoAsync("CEL", CancellationToken.None);

        Assert.Null(resultado);
        _mockLogger.Verify(l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()), Times.Once);
    }
}
