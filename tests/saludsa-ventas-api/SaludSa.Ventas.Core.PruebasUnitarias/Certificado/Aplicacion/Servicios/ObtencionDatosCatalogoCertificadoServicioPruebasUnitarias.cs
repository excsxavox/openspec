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

    private ObtencionDatosCatalogoCertificadoServicio CrearServicio()
    {
        return new ObtencionDatosCatalogoCertificadoServicio(
            _mockServicioCatalogos.Object,
            _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosCatalogoCertificadoServicio(
                null!,
                _mockLogger.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosCatalogoCertificadoServicio(
                _mockServicioCatalogos.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerGuidTipoContactoAsync

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCodigoValido_DeberiaRetornarGuid()
    {
        var servicio = CrearServicio();
        var codigoTipoContacto = "EMAIL";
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

        var resultado = await servicio.ObtenerGuidTipoContactoAsync(codigoTipoContacto, CancellationToken.None);

        Assert.Equal(guidEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var servicio = CrearServicio();

        var resultado = await servicio.ObtenerGuidTipoContactoAsync(null!, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCodigoVacio_DeberiaRetornarNull()
    {
        var servicio = CrearServicio();

        var resultado = await servicio.ObtenerGuidTipoContactoAsync("", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCatalogoVacio_DeberiaRetornarNull()
    {
        var servicio = CrearServicio();
        var catalogo = new CatalogoCompleto { Variables = new List<CatalogoVariable>() };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);

        var resultado = await servicio.ObtenerGuidTipoContactoAsync("EMAIL", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCatalogoNull_DeberiaRetornarNull()
    {
        var servicio = CrearServicio();

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        var resultado = await servicio.ObtenerGuidTipoContactoAsync("EMAIL", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConCodigoConGuion_DeberiaNormalizarYBuscar()
    {
        var servicio = CrearServicio();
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

        var resultado = await servicio.ObtenerGuidTipoContactoAsync("TIPO_CONTACTO_EMAIL", CancellationToken.None);

        Assert.Equal(guidEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerGuidTipoContactoAsync_ConExcepcion_DeberiaRetornarNullYLoggear()
    {
        var servicio = CrearServicio();

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await servicio.ObtenerGuidTipoContactoAsync("EMAIL", CancellationToken.None);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener GUID de tipo de contacto")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerNombreCiudadAsync

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConCodigoValido_DeberiaRetornarNombre()
    {
        var servicio = CrearServicio();
        var codigoCiudad = "UIO";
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

        var resultado = await servicio.ObtenerNombreCiudadAsync(codigoCiudad, CancellationToken.None);

        Assert.Equal(nombreEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConGuidValido_DeberiaRetornarNombre()
    {
        var servicio = CrearServicio();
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

        var resultado = await servicio.ObtenerNombreCiudadAsync(guidCiudad.ToString(), CancellationToken.None);

        Assert.Equal(nombreEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var servicio = CrearServicio();

        var resultado = await servicio.ObtenerNombreCiudadAsync(null, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConCodigoVacio_DeberiaRetornarNull()
    {
        var servicio = CrearServicio();

        var resultado = await servicio.ObtenerNombreCiudadAsync("", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConCatalogoVacio_DeberiaRetornarNull()
    {
        var servicio = CrearServicio();
        var catalogo = new CatalogoCompleto { Variables = new List<CatalogoVariable>() };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);

        var resultado = await servicio.ObtenerNombreCiudadAsync("UIO", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombreCiudadAsync_ConExcepcion_DeberiaRetornarNullYLoggear()
    {
        var servicio = CrearServicio();

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("ciudades", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await servicio.ObtenerNombreCiudadAsync("UIO", CancellationToken.None);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener nombre de ciudad")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion
}
