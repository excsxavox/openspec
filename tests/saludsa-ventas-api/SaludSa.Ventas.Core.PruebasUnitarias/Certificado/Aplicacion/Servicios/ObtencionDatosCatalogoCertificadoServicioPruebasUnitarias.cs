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
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosCatalogoCertificadoServicio(null!, _mockLogger.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosCatalogoCertificadoServicio(_mockServicioCatalogos.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCodigoValido_DeberiaRetornarGuid()
    {
        var guidEsperado = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    CodigoVariable = "EMAIL",
                    IdCatalogoDetalles = guidEsperado,
                    EstaActiva = true,
                    Orden = 1
                }
            }
        };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);

        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);
        var resultado = await sut.ObtenerGuidTipoContactoAsync("EMAIL", CancellationToken.None);

        Assert.Equal(guidEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);

        var resultado = await sut.ObtenerGuidTipoContactoAsync(null!, CancellationToken.None);

        Assert.Null(resultado);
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
    public async Task ObtenerGuidTipoContactoAsync_ConCatalogoVacio_DeberiaRetornarNull()
    {
        var catalogo = new CatalogoCompleto { Variables = new List<CatalogoVariable>() };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);

        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);
        var resultado = await sut.ObtenerGuidTipoContactoAsync("EMAIL", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCatalogoNull_DeberiaRetornarNull()
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);

        var resultado = await sut.ObtenerGuidTipoContactoAsync("EMAIL", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCodigoConGuion_DeberiaNormalizarYBuscar()
    {
        var guidEsperado = Guid.NewGuid();
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    CodigoVariable = "TIPO_CONTACTO_EMAIL",
                    IdCatalogoDetalles = guidEsperado,
                    EstaActiva = true,
                    Orden = 1
                }
            }
        };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);

        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);
        var resultado = await sut.ObtenerGuidTipoContactoAsync("TIPO_CONTACTO_EMAIL", CancellationToken.None);

        Assert.Equal(guidEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConExcepcion_DeberiaRetornarNullYLoggear()
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);
        var resultado = await sut.ObtenerGuidTipoContactoAsync("EMAIL", CancellationToken.None);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener GUID de tipo de contacto")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConCodigoValido_DeberiaRetornarNombre()
    {
        var nombreEsperado = "Quito";
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    CodigoVariable = "UIO",
                    Descripcion = nombreEsperado,
                    EstaActiva = true
                }
            }
        };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);

        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);
        var resultado = await sut.ObtenerNombreCiudadAsync("UIO", CancellationToken.None);

        Assert.Equal(nombreEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConGuidValido_DeberiaRetornarNombre()
    {
        var guidCiudad = Guid.NewGuid();
        var nombreEsperado = "Quito";
        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = guidCiudad,
                    Descripcion = nombreEsperado,
                    EstaActiva = true
                }
            }
        };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);

        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);
        var resultado = await sut.ObtenerNombreCiudadAsync(guidCiudad.ToString(), CancellationToken.None);

        Assert.Equal(nombreEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);

        var resultado = await sut.ObtenerNombreCiudadAsync(null, CancellationToken.None);

        Assert.Null(resultado);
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
    public async Task ObtenerNombreCiudadAsync_ConExcepcion_DeberiaRetornarNullYLoggear()
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var sut = CrearSut(_mockServicioCatalogos.Object, _mockLogger.Object);
        var resultado = await sut.ObtenerNombreCiudadAsync("UIO", CancellationToken.None);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener nombre de ciudad")),
                It.IsAny<Exception>()),
            Times.Once);
    }
}
