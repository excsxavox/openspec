using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosAgenciaAsesorServicio"/>.
/// </summary>
public class ObtencionDatosAgenciaAsesorServicioPruebasUnitarias
{
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IInmuebleRepositorio> _mockInmuebleRepositorio;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ObtencionDatosAgenciaAsesorServicioPruebasUnitarias()
    {
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockInmuebleRepositorio = new Mock<IInmuebleRepositorio>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ObtencionDatosAgenciaAsesorServicio CrearSut(
        IServicioUsuarios servicioUsuarios,
        IInmuebleRepositorio inmuebleRepositorio,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort logger)
    {
        return new ObtencionDatosAgenciaAsesorServicio(
            servicioUsuarios,
            inmuebleRepositorio,
            servicioCatalogos,
            logger);
    }

    private static Venta CrearVenta(
        Guid idVentas,
        Guid idCompania,
        Guid idLugar,
        string? usuarioCreacion = null)
    {
        var venta = new Venta
        {
            IdVentas = idVentas,
            IdCompania = idCompania,
            IdLugar = idLugar
        };
        if (usuarioCreacion != null)
        {
            var prop = typeof(Venta).BaseType!.GetProperty("UsuarioCreacion");
            prop!.SetValue(venta, usuarioCreacion);
        }
        return venta;
    }

    [Fact]
    public void Constructor_ConServicioUsuariosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosAgenciaAsesorServicio(
                null!,
                _mockInmuebleRepositorio.Object,
                _mockServicioCatalogos.Object,
                _mockLogger.Object));
        Assert.Equal("servicioUsuarios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConInmuebleRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosAgenciaAsesorServicio(
                _mockServicioUsuarios.Object,
                null!,
                _mockServicioCatalogos.Object,
                _mockLogger.Object));
        Assert.Equal("inmuebleRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosAgenciaAsesorServicio(
                _mockServicioUsuarios.Object,
                _mockInmuebleRepositorio.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosAgenciaAsesorServicio(
                _mockServicioUsuarios.Object,
                _mockInmuebleRepositorio.Object,
                _mockServicioCatalogos.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConDatosCompletos_DeberiaRetornarTodosLosDatos()
    {
        var idLugar = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idUsuario = Guid.NewGuid();
        var idVentas = Guid.NewGuid();
        var idTipoBien = Guid.NewGuid().ToString();
        var venta = CrearVenta(idVentas, idCompania, idLugar, idUsuario.ToString());

        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoBien = idTipoBien
        };

        _mockServicioUsuarios
            .Setup(s => s.ObtenerNombreLugarAsync(idLugar, idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Quito");

        _mockServicioUsuarios
            .Setup(s => s.ObtenerInformacionUsuariosAsync(
                It.Is<IEnumerable<Guid>>(ids => ids.Contains(idUsuario)),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>
            {
                { idUsuario, ("Juan Pérez", "1234567890", "juan.perez") }
            });

        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);

        var catalogo = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = Guid.Parse(idTipoBien),
                    Descripcion = "Casa",
                    EstaActiva = true
                }
            }
        };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_ESTRUCTURAS", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);

        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);
        var (ciudad, nombreAsesor, tipoEstructura) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Equal("Quito", ciudad);
        Assert.Equal("Juan Pérez", nombreAsesor);
        Assert.Equal("Casa", tipoEstructura);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConIdLugarVacio_DeberiaRetornarNullParaCiudad()
    {
        var venta = CrearVenta(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty);
        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);

        var (ciudad, _, _) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(ciudad);
        _mockServicioUsuarios.Verify(s => s.ObtenerNombreLugarAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConUsuarioCreacionVacio_DeberiaRetornarNullParaAsesor()
    {
        var venta = CrearVenta(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "");
        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);

        var (_, nombreAsesor, _) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(nombreAsesor);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConUsuarioCreacionInvalido_DeberiaRetornarNullParaAsesor()
    {
        var venta = CrearVenta(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "no-es-un-guid");
        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);

        var (_, nombreAsesor, _) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(nombreAsesor);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConInmuebleNull_DeberiaRetornarNullParaTipoEstructura()
    {
        var idVentas = Guid.NewGuid();
        var venta = CrearVenta(idVentas, Guid.NewGuid(), Guid.NewGuid());

        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Inmueble?)null);

        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);
        var (_, _, tipoEstructura) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(tipoEstructura);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConIdCatTipoBienVacio_DeberiaRetornarNullParaTipoEstructura()
    {
        var idVentas = Guid.NewGuid();
        var venta = CrearVenta(idVentas, Guid.NewGuid(), Guid.NewGuid());

        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoBien = ""
        };

        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);

        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);
        var (_, _, tipoEstructura) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(tipoEstructura);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConExcepcionEnCiudad_DeberiaRetornarNullYLoggear()
    {
        var idLugar = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var venta = CrearVenta(Guid.NewGuid(), idCompania, idLugar);

        _mockServicioUsuarios
            .Setup(s => s.ObtenerNombreLugarAsync(idLugar, idCompania, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);
        var (ciudad, _, _) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(ciudad);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener ciudad de la agencia")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConExcepcionEnAsesor_DeberiaRetornarNullYLoggear()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var venta = CrearVenta(Guid.NewGuid(), idCompania, Guid.NewGuid(), idUsuario.ToString());

        _mockServicioUsuarios
            .Setup(s => s.ObtenerInformacionUsuariosAsync(
                It.IsAny<IEnumerable<Guid>>(),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);
        var (_, nombreAsesor, _) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(nombreAsesor);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener nombre del asesor")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConExcepcionEnTipoEstructura_DeberiaRetornarNullYLoggear()
    {
        var idVentas = Guid.NewGuid();
        var venta = CrearVenta(idVentas, Guid.NewGuid(), Guid.NewGuid());

        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoBien = Guid.NewGuid().ToString()
        };

        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);

        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_ESTRUCTURAS", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);
        var (_, _, tipoEstructura) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(tipoEstructura);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener tipo de estructura del inmueble")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_CuandoElMaestroNoListaElGuid_ResuelvePorIdDetalleCatalogo()
    {
        var idVentas = Guid.NewGuid();
        var idTipoBien = Guid.NewGuid();
        var venta = CrearVenta(idVentas, Guid.NewGuid(), Guid.NewGuid());

        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoBien = idTipoBien.ToString()
        };

        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);

        var catalogoVacio = new CatalogoCompleto { Variables = new List<CatalogoVariable>() };
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_ESTRUCTURAS", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoVacio);
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("tipo_estructuras", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoVacio);

        _mockServicioCatalogos
            .Setup(s => s.ObtenerDetalleCatalogoPorIdAsync(idTipoBien, It.IsAny<CancellationToken>()))
            .ReturnsAsync(("Casa unifamiliar", (Guid?)null));

        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);
        var (_, _, tipoEstructura) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Equal("Casa unifamiliar", tipoEstructura);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_CuandoDetallePorIdFalla_BuscaEnCatalogoTipoBien()
    {
        var idVentas = Guid.NewGuid();
        var idTipoBien = Guid.NewGuid();
        var venta = CrearVenta(idVentas, Guid.NewGuid(), Guid.NewGuid());

        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoBien = idTipoBien.ToString()
        };

        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);

        var catalogoVacio = new CatalogoCompleto { Variables = new List<CatalogoVariable>() };
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_ESTRUCTURAS", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoVacio);
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("tipo_estructuras", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoVacio);

        _mockServicioCatalogos
            .Setup(s => s.ObtenerDetalleCatalogoPorIdAsync(idTipoBien, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((string Valor, Guid? IdCatalogoDetallePadre)?)null);

        var catalogoTipoBien = new CatalogoCompleto
        {
            Variables = new List<CatalogoVariable>
            {
                new()
                {
                    IdCatalogoDetalles = idTipoBien,
                    Descripcion = "Edificio",
                    CodigoVariable = "@prmX",
                    EstaActiva = true
                }
            }
        };
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_BIEN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoTipoBien);
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPOS_BIEN", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoVacio);
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPO_ESTRUCTURA", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoVacio);
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync("TIPOS_ESTRUCTURA", It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoVacio);

        var sut = CrearSut(_mockServicioUsuarios.Object, _mockInmuebleRepositorio.Object, _mockServicioCatalogos.Object, _mockLogger.Object);
        var (_, _, tipoEstructura) = await sut.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Equal("Edificio", tipoEstructura);
    }
}
