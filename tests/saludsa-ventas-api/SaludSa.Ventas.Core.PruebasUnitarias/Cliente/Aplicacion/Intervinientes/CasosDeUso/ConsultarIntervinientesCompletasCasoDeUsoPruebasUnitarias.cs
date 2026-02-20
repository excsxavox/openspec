using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Intervinientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarIntervinientesCompletasCasoDeUso.
/// </summary>
public class ConsultarIntervinientesCompletasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarIntervinientesCasoDeUso _consultarIntervinientesCasoDeUso;
    private readonly ConsultarIntervinientesCompletasCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para ConsultarIntervinientesCompletasCasoDeUso.
    /// </summary>
    public ConsultarIntervinientesCompletasCasoDeUsoPruebasUnitarias()
    {
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();

        _consultarIntervinientesCasoDeUso = new ConsultarIntervinientesCasoDeUso(
            _mockIntervinienteRepositorio.Object,
            _mockLogger.Object);

        _casoDeUso = new ConsultarIntervinientesCompletasCasoDeUso(
            _consultarIntervinientesCasoDeUso,
            _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConConsultarIntervinientesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIntervinientesCompletasCasoDeUso(
                null!,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockLogger.Object));
        Assert.Equal("consultarIntervinientesCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIntervinientesCompletasCasoDeUso(
                _consultarIntervinientesCasoDeUso,
                null!,
                _mockContactoRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIntervinientesCompletasCasoDeUso(
                _consultarIntervinientesCasoDeUso,
                _mockClienteRepositorio.Object,
                null!,
                _mockIntervinienteRepositorio.Object,
                _mockLogger.Object));
        Assert.Equal("contactoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIntervinientesCompletasCasoDeUso(
                _consultarIntervinientesCasoDeUso,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIntervinientesCompletasCasoDeUso(
                _consultarIntervinientesCasoDeUso,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdClienteExistente_DeberiaRetornarIntervinienteCompleto()
    {
        var idCompania = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var request = new ConsultarIntervinientesCompletasRequest(
            IdCompania: idCompania,
            IdClientes: idCliente);

        var cliente = new Entidades.Cliente(
            Guid.NewGuid(),
            new Entidades.Cliente.ClienteConfiguracion { IdCatGenero = "MASCULINO" },
            "test");

        var interviniente = new Interviniente(
            new DatosInterviniente(
                IdCompania: idCompania,
                IdCatTipoIdentificacion: "CEDULA",
                NumeroIdentificacion: "1234567890",
                Nombres: "Juan",
                Apellidos: "Perez",
                IdCatProvincia: "PICHINCHA",
                IdCatCiudad: "QUITO",
                Direccion: "Av. Test"),
            "test");

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<Guid>(), It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdClienteNoExistente_DeberiaRetornarListaVacia()
    {
        var idCompania = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var request = new ConsultarIntervinientesCompletasRequest(
            IdCompania: idCompania,
            IdClientes: idCliente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacion_DeberiaRetornarInterviniente()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarIntervinientesCompletasRequest(
            IdCompania: idCompania,
            NumeroIdentificacion: "1234567890");

        var interviniente = new Interviniente(
            new DatosInterviniente(
                IdCompania: idCompania,
                IdCatTipoIdentificacion: "CEDULA",
                NumeroIdentificacion: "1234567890",
                Nombres: "Juan",
                Apellidos: "Perez",
                IdCatProvincia: "PICHINCHA",
                IdCatCiudad: "QUITO",
                Direccion: "Av. Test"),
            "test");

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync("1234567890", It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Cliente?)null);

        _mockContactoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<Guid>(), It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaLanzarInvalidOperationException()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarIntervinientesCompletasRequest(
            IdCompania: idCompania,
            IdClientes: Guid.NewGuid());

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request));

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
