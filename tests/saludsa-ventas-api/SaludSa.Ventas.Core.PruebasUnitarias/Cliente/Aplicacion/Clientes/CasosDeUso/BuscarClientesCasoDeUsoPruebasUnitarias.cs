using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para BuscarClientesCasoDeUso.
/// </summary>
public class BuscarClientesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly BuscarClientesCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para BuscarClientesCasoDeUso.
    /// </summary>
    public BuscarClientesCasoDeUsoPruebasUnitarias()
    {
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new BuscarClientesCasoDeUso(
            _mockIntervinienteRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BuscarClientesCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BuscarClientesCasoDeUso(_mockIntervinienteRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var idCompania = Guid.NewGuid();
        var request = new BuscarClientesRequest(IdCompania: idCompania, NombresApellidos: "Juan");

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
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                1, 10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Interviniente> { interviniente }, 1));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Single(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaSinPaginacion()
    {
        var idCompania = Guid.NewGuid();
        var request = new BuscarClientesRequest(IdCompania: idCompania);

        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente>());

        var resultado = await _casoDeUso.EjecutarAsync(request, null, null);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsPaginada);
        Assert.Empty(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRegistrarErrorYLanzarInvalidOperation()
    {
        var idCompania = Guid.NewGuid();
        var request = new BuscarClientesRequest(IdCompania: idCompania);

        _mockIntervinienteRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 10));

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
