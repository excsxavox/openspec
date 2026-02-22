using System.Reflection;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosIntervinientesServicio"/>.
/// </summary>
public class ObtencionDatosIntervinientesServicioPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ObtencionDatosIntervinientesServicioPruebasUnitarias()
    {
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private ObtencionDatosIntervinientesServicio CrearServicio()
    {
        return new ObtencionDatosIntervinientesServicio(
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosIntervinientesServicio(
                null!,
                _mockIntervinienteRepositorio.Object,
                _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosIntervinientesServicio(
                _mockClienteRepositorio.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosIntervinientesServicio(
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerDatosIntervinientePorClienteAsync

    [Fact]
    public async Task ObtenerDatosIntervinientePorClienteAsync_ConClienteYIntervinienteValidos_DeberiaRetornarDatos()
    {
        var servicio = CrearServicio();
        var idCliente = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();

        var cliente = new Entidades.Cliente(
            idInterviniente,
            new Entidades.Cliente.ClienteConfiguracion(),
            "test");
        EstablecerPropiedad(cliente, "IdClientes", idCliente);

        var datosInterviniente = new Entidades.DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: "Test",
            Apellidos: "User",
            IdCatProvincia: "PICH",
            IdCatCiudad: "UIO",
            Direccion: "Calle Principal 123",
            CorreoElectronico: "test@example.com");
        var interviniente = new Entidades.Interviniente(datosInterviniente, "test");
        EstablecerPropiedad(interviniente, "IdIntervinientes", idInterviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        var resultado = await servicio.ObtenerDatosIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Equal("Calle Principal 123", resultado.Direccion);
        Assert.Equal("test@example.com", resultado.Email);
    }

    [Fact]
    public async Task ObtenerDatosIntervinientePorClienteAsync_ConClienteNoEncontrado_DeberiaRetornarNulls()
    {
        var servicio = CrearServicio();
        var idCliente = Guid.NewGuid();

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);

        var resultado = await servicio.ObtenerDatosIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Null(resultado.Direccion);
        Assert.Null(resultado.Email);
    }

    [Fact]
    public async Task ObtenerDatosIntervinientePorClienteAsync_ConIdIntervinienteVacio_DeberiaRetornarNulls()
    {
        var servicio = CrearServicio();
        var idCliente = Guid.NewGuid();
        var idIntervinienteTemp = Guid.NewGuid();

        // Create cliente with valid IdIntervinientes first, then set it to Empty using reflection
        var cliente = new Entidades.Cliente(
            idIntervinienteTemp,
            new Entidades.Cliente.ClienteConfiguracion(),
            "test");
        EstablecerPropiedad(cliente, "IdClientes", idCliente);
        EstablecerPropiedad(cliente, "IdIntervinientes", Guid.Empty);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        var resultado = await servicio.ObtenerDatosIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Null(resultado.Direccion);
        Assert.Null(resultado.Email);
    }

    [Fact]
    public async Task ObtenerDatosIntervinientePorClienteAsync_ConIntervinienteNoEncontrado_DeberiaRetornarNulls()
    {
        var servicio = CrearServicio();
        var idCliente = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();

        var cliente = new Entidades.Cliente(
            idInterviniente,
            new Entidades.Cliente.ClienteConfiguracion(),
            "test");
        EstablecerPropiedad(cliente, "IdClientes", idCliente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Interviniente?)null);

        var resultado = await servicio.ObtenerDatosIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Null(resultado.Direccion);
        Assert.Null(resultado.Email);
    }

    [Fact]
    public async Task ObtenerDatosIntervinientePorClienteAsync_ConExcepcion_DeberiaRetornarNullsYLoggear()
    {
        var servicio = CrearServicio();
        var idCliente = Guid.NewGuid();

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await servicio.ObtenerDatosIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Null(resultado.Direccion);
        Assert.Null(resultado.Email);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener datos de interviniente")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerDatosContactoIntervinientePorClienteAsync

    [Fact]
    public async Task ObtenerDatosContactoIntervinientePorClienteAsync_ConCelular_DeberiaRetornarCelular()
    {
        var servicio = CrearServicio();
        var idCliente = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();

        var cliente = new Entidades.Cliente(
            idInterviniente,
            new Entidades.Cliente.ClienteConfiguracion(),
            "test");
        EstablecerPropiedad(cliente, "IdClientes", idCliente);

        var datosInterviniente = new Entidades.DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: "Test",
            Apellidos: "User",
            IdCatProvincia: "PICH",
            IdCatCiudad: "UIO",
            Direccion: "Calle Principal 123",
            Telefono: "0222222222",
            Celular: "0999999999",
            CorreoElectronico: "test@example.com");
        var interviniente = new Entidades.Interviniente(datosInterviniente, "test");
        EstablecerPropiedad(interviniente, "IdIntervinientes", idInterviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        var resultado = await servicio.ObtenerDatosContactoIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Equal("test@example.com", resultado.Email);
        Assert.NotNull(resultado.Telefono);
        Assert.Null(resultado.Ciudad);
    }

    [Fact]
    public async Task ObtenerDatosContactoIntervinientePorClienteAsync_SinCelularConTelefono_DeberiaRetornarTelefono()
    {
        var servicio = CrearServicio();
        var idCliente = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();

        var cliente = new Entidades.Cliente(
            idInterviniente,
            new Entidades.Cliente.ClienteConfiguracion(),
            "test");
        EstablecerPropiedad(cliente, "IdClientes", idCliente);

        var datosInterviniente = new Entidades.DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: "Test",
            Apellidos: "User",
            IdCatProvincia: "PICH",
            IdCatCiudad: "UIO",
            Direccion: "Calle Principal 123",
            Telefono: "0222222222",
            Celular: null,
            CorreoElectronico: "test@example.com");
        var interviniente = new Entidades.Interviniente(datosInterviniente, "test");
        EstablecerPropiedad(interviniente, "IdIntervinientes", idInterviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        var resultado = await servicio.ObtenerDatosContactoIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Equal("test@example.com", resultado.Email);
        Assert.NotNull(resultado.Telefono);
    }

    [Fact]
    public async Task ObtenerDatosContactoIntervinientePorClienteAsync_ConClienteNoEncontrado_DeberiaRetornarNulls()
    {
        var servicio = CrearServicio();
        var idCliente = Guid.NewGuid();

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);

        var resultado = await servicio.ObtenerDatosContactoIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Null(resultado.Email);
        Assert.Null(resultado.Telefono);
        Assert.Null(resultado.Ciudad);
    }

    [Fact]
    public async Task ObtenerDatosContactoIntervinientePorClienteAsync_ConExcepcion_DeberiaRetornarNullsYLoggear()
    {
        var servicio = CrearServicio();
        var idCliente = Guid.NewGuid();

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await servicio.ObtenerDatosContactoIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Null(resultado.Email);
        Assert.Null(resultado.Telefono);
        Assert.Null(resultado.Ciudad);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al obtener datos de contacto de interviniente")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    /// <summary>
    /// Establece una propiedad usando reflection (para propiedades con setter privado)
    /// </summary>
    private static void EstablecerPropiedad(object objeto, string nombrePropiedad, object valor)
    {
        var propiedad = objeto.GetType().GetProperty(
            nombrePropiedad,
            BindingFlags.Public | BindingFlags.Instance);
        var setter = propiedad?.GetSetMethod(nonPublic: true);
        setter?.Invoke(objeto, new[] { valor });
    }
}
