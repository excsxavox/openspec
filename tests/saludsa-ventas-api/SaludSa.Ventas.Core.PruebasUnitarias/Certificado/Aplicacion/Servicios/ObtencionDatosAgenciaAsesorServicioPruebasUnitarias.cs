using Moq;
using SaludSa.Compartido.Dominio.Entidades;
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

    private ObtencionDatosAgenciaAsesorServicio CrearServicio()
    {
        return new ObtencionDatosAgenciaAsesorServicio(
            _mockServicioUsuarios.Object,
            _mockInmuebleRepositorio.Object,
            _mockServicioCatalogos.Object,
            _mockLogger.Object);
    }

    private Venta CrearVenta(
        Guid? idLugar = null,
        Guid? idCompania = null,
        string? usuarioCreacion = null)
    {
        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdLugar = idLugar ?? Guid.NewGuid(),
            IdCompania = idCompania ?? Guid.NewGuid()
        };
        if (!string.IsNullOrEmpty(usuarioCreacion))
        {
            venta.MarcarCreacion(usuarioCreacion);
        }
        return venta;
    }

    #region Constructor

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

    #endregion

    #region ObtenerDatosAgenciaAsesorInmuebleAsync

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConDatosCompletos_DeberiaRetornarTodosLosDatos()
    {
        var servicio = CrearServicio();
        var idLugar = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idUsuario = Guid.NewGuid();
        var idVentas = Guid.NewGuid();
        var idTipoBien = Guid.NewGuid().ToString();

        var venta = CrearVenta(idLugar, idCompania, idUsuario.ToString());
        venta.IdVentas = idVentas;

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
            .ReturnsAsync(new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion)>
            {
                { idUsuario, ("Juan Pérez", "1234567890") }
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

        var resultado = await servicio.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Equal("Quito", resultado.CiudadAgencia);
        Assert.Equal("Juan Pérez", resultado.NombreAsesor);
        Assert.Equal("Casa", resultado.TipoEstructura);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConIdLugarVacio_DeberiaRetornarNullParaCiudad()
    {
        var servicio = CrearServicio();
        var venta = CrearVenta(Guid.Empty);

        var resultado = await servicio.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(resultado.CiudadAgencia);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConUsuarioCreacionVacio_DeberiaRetornarNullParaAsesor()
    {
        var servicio = CrearServicio();
        var venta = CrearVenta();
        venta.MarcarCreacion("");

        var resultado = await servicio.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(resultado.NombreAsesor);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConUsuarioCreacionInvalido_DeberiaRetornarNullParaAsesor()
    {
        var servicio = CrearServicio();
        var venta = CrearVenta();
        venta.MarcarCreacion("no-es-un-guid");

        var resultado = await servicio.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(resultado.NombreAsesor);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConInmuebleNull_DeberiaRetornarNullParaTipoEstructura()
    {
        var servicio = CrearServicio();
        var idVentas = Guid.NewGuid();
        var venta = CrearVenta();
        venta.IdVentas = idVentas;

        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Inmueble?)null);

        var resultado = await servicio.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(resultado.TipoEstructura);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConIdCatTipoBienVacio_DeberiaRetornarNullParaTipoEstructura()
    {
        var servicio = CrearServicio();
        var idVentas = Guid.NewGuid();
        var venta = CrearVenta();
        venta.IdVentas = idVentas;

        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoBien = ""
        };

        _mockInmuebleRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);

        var resultado = await servicio.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(resultado.TipoEstructura);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConExcepcionEnCiudad_DeberiaRetornarNullYLoggear()
    {
        var servicio = CrearServicio();
        var idLugar = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var venta = CrearVenta(idLugar, idCompania);

        _mockServicioUsuarios
            .Setup(s => s.ObtenerNombreLugarAsync(idLugar, idCompania, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await servicio.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(resultado.CiudadAgencia);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener ciudad de la agencia")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConExcepcionEnAsesor_DeberiaRetornarNullYLoggear()
    {
        var servicio = CrearServicio();
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var venta = CrearVenta(idCompania: idCompania, usuarioCreacion: idUsuario.ToString());

        _mockServicioUsuarios
            .Setup(s => s.ObtenerInformacionUsuariosAsync(
                It.IsAny<IEnumerable<Guid>>(),
                idCompania,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await servicio.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(resultado.NombreAsesor);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener nombre del asesor")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosAgenciaAsesorInmuebleAsync_ConExcepcionEnTipoEstructura_DeberiaRetornarNullYLoggear()
    {
        var servicio = CrearServicio();
        var idVentas = Guid.NewGuid();
        var venta = CrearVenta();
        venta.IdVentas = idVentas;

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

        var resultado = await servicio.ObtenerDatosAgenciaAsesorInmuebleAsync(venta, CancellationToken.None);

        Assert.Null(resultado.TipoEstructura);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener tipo de estructura del inmueble")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion
}
