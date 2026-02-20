using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarClientesCasoDeUso
/// </summary>
public class ConsultarClientesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarClientesCasoDeUso _casoDeUso;

    public ConsultarClientesCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IClienteRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarClientesCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = new ConsultarClientesRequest();
        var clienteActivo = CrearClienteActivo();

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                1, 10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente> { clienteActivo }, 1));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 10);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Single(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarTodosLosRegistros()
    {
        var request = new ConsultarClientesRequest();

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Entidades.Cliente>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsPaginada);
        Assert.Empty(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacionYListaVacia_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarClientesRequest();

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Cliente>(), 0));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 10);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRegistrarErrorYRelanzar()
    {
        var request = new ConsultarClientesRequest();

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarClientesFiltros>(),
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

    [Fact]
    public async Task EjecutarAsync_ConFiltros_DeberiaFiltrarCorrectamente()
    {
        var idInterviniente = Guid.NewGuid();
        var request = new ConsultarClientesRequest(
            IdInterviniente: idInterviniente,
            IdCatGenero: "M");

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.Is<ConsultarClientesFiltros>(f =>
                    f.IdInterviniente == idInterviniente && f.IdCatGenero == "M"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Entidades.Cliente>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        _mockRepositorio.Verify(
            r => r.ConsultarTodosAsync(
                It.Is<ConsultarClientesFiltros>(f =>
                    f.IdInterviniente == idInterviniente && f.IdCatGenero == "M"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static Entidades.Cliente CrearClienteActivo()
    {
        var configuracion = new Entidades.Cliente.ClienteConfiguracion
        {
            IdCatGenero = "M",
            IdCatEstadoCivil = "SOLTERO",
            IdCatNacionalidad = "EC",
            IdCatProvinciaNacimiento = "PICH",
            FechaNacimiento = new DateTime(1990, 1, 1),
            IdCatProvinciaResidencia = "PICH",
            IdCatCiudadResidencia = "QUITO",
            IdCatOcupacion = "ING"
        };
        return new Entidades.Cliente(Guid.NewGuid(), configuracion, "test");
    }
}
