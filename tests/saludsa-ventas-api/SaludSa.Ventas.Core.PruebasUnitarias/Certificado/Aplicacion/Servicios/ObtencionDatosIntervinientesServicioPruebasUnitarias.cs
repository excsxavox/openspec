using System.Runtime.Serialization;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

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

    private static ObtencionDatosIntervinientesServicio CrearSut(
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        ILoggerPort logger)
    {
        return new ObtencionDatosIntervinientesServicio(clienteRepositorio, intervinienteRepositorio, logger);
    }

    private static Interviniente CrearInterviniente(string direccion = "Calle Test", string correo = "test@test.com", string? celular = null, string? telefono = null)
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "C",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Perez",
            IdCatProvincia: null,
            IdCatCiudad: null,
            Direccion: direccion,
            Telefono: telefono,
            CorreoElectronico: correo,
            Celular: celular);
        return new Interviniente(datos, "test");
    }

    /// <summary>
    /// Crea un cliente con IdIntervinientes configurado (usando reflexión porque la entidad tiene constructor privado).
    /// </summary>
    private static ClienteEntity CrearClienteConInterviniente(Guid idIntervinientes)
    {
        var cliente = (ClienteEntity)FormatterServices.GetUninitializedObject(typeof(ClienteEntity));
        typeof(ClienteEntity).GetProperty(nameof(ClienteEntity.IdIntervinientes))!.SetValue(cliente, idIntervinientes);
        typeof(ClienteEntity).GetProperty(nameof(ClienteEntity.IdClientes))!.SetValue(cliente, Guid.NewGuid());
        return cliente;
    }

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

    [Fact]
    public async Task ObtenerDatosIntervinientePorClienteAsync_ClienteNull_DeberiaRetornarNulls()
    {
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntity?)null);
        var sut = CrearSut(_mockClienteRepositorio.Object, _mockIntervinienteRepositorio.Object, _mockLogger.Object);

        var (direccion, email) = await sut.ObtenerDatosIntervinientePorClienteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(direccion);
        Assert.Null(email);
    }

    [Fact]
    public async Task ObtenerDatosIntervinientePorClienteAsync_ClienteConIdIntervinientesVacio_DeberiaRetornarNulls()
    {
        var cliente = CrearClienteConInterviniente(Guid.Empty);
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);
        var sut = CrearSut(_mockClienteRepositorio.Object, _mockIntervinienteRepositorio.Object, _mockLogger.Object);

        var (direccion, email) = await sut.ObtenerDatosIntervinientePorClienteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(direccion);
        Assert.Null(email);
    }

    [Fact]
    public async Task ObtenerDatosIntervinientePorClienteAsync_IntervinienteEncontrado_DeberiaRetornarDireccionYEmail()
    {
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var interviniente = CrearInterviniente("Av. Principal 123", "contacto@mail.com");
        var cliente = CrearClienteConInterviniente(idInterviniente);
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        var sut = CrearSut(_mockClienteRepositorio.Object, _mockIntervinienteRepositorio.Object, _mockLogger.Object);

        var (direccion, email) = await sut.ObtenerDatosIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Equal("Av. Principal 123", direccion);
        Assert.Equal("contacto@mail.com", email);
    }

    [Fact]
    public async Task ObtenerDatosContactoIntervinientePorClienteAsync_IntervinienteConCelular_DeberiaRetornarTelefonoDesdeCelular()
    {
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var interviniente = CrearInterviniente("Calle", "e@e.com", celular: "0991234567");
        var cliente = CrearClienteConInterviniente(idInterviniente);
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        var sut = CrearSut(_mockClienteRepositorio.Object, _mockIntervinienteRepositorio.Object, _mockLogger.Object);

        var (email, telefono, ciudad) = await sut.ObtenerDatosContactoIntervinientePorClienteAsync(idCliente, CancellationToken.None);

        Assert.Equal("e@e.com", email);
        Assert.NotNull(telefono);
        Assert.Null(ciudad);
    }

    [Fact]
    public async Task ObtenerDatosIntervinientePorClienteAsync_CuandoRepositorioLanzaExcepcion_DeberiaRetornarNullsYRegistrarError()
    {
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error BD"));
        var sut = CrearSut(_mockClienteRepositorio.Object, _mockIntervinienteRepositorio.Object, _mockLogger.Object);

        var (direccion, email) = await sut.ObtenerDatosIntervinientePorClienteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(direccion);
        Assert.Null(email);
        _mockLogger.Verify(l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()), Times.Once);
    }
}
