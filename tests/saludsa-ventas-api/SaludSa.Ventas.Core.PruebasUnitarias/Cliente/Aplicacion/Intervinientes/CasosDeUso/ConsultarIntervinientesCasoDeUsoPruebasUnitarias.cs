using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Intervinientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarIntervinientesCasoDeUso.
/// </summary>
public class ConsultarIntervinientesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IIntervinienteRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarIntervinientesCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para ConsultarIntervinientesCasoDeUso.
    /// </summary>
    public ConsultarIntervinientesCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarIntervinientesCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIntervinientesCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIntervinientesCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarIntervinientesRequest();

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

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                1, 10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Interviniente> { interviniente }, 1));

        var resultado = await _casoDeUso.EjecutarAsync(request, idCompania, 1, 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Single(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaSinPaginacion()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarIntervinientesRequest();

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente>());

        var resultado = await _casoDeUso.EjecutarAsync(request, idCompania, null, null);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsPaginada);
        Assert.Empty(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacionYListaVacia_DeberiaRetornarListaVacia()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarIntervinientesRequest();

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Interviniente>(), 0));

        var resultado = await _casoDeUso.EjecutarAsync(request, idCompania, 1, 10);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRegistrarErrorYRelanzar()
    {
        var idCompania = Guid.NewGuid();
        var request = new ConsultarIntervinientesRequest();

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarIntervinientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, idCompania, 1, 10));

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
