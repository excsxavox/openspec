using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntidad = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarClientesListadoCasoDeUso.
/// </summary>
public class ConsultarClientesListadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarClientesListadoCasoDeUso _casoDeUso;

    public ConsultarClientesListadoCasoDeUsoPruebasUnitarias()
    {
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarClientesListadoCasoDeUso(
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockVentaRepositorio.Object,
            _mockServicioUsuarios.Object,
            _mockServicioCatalogos.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesListadoCasoDeUso(
                null!,
                _mockIntervinienteRepositorio.Object,
                _mockVentaRepositorio.Object,
                _mockServicioUsuarios.Object,
                _mockServicioCatalogos.Object,
                _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesListadoCasoDeUso(
                _mockClienteRepositorio.Object,
                null!,
                _mockVentaRepositorio.Object,
                _mockServicioUsuarios.Object,
                _mockServicioCatalogos.Object,
                _mockLogger.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesListadoCasoDeUso(
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                null!,
                _mockServicioUsuarios.Object,
                _mockServicioCatalogos.Object,
                _mockLogger.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesListadoCasoDeUso(
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockVentaRepositorio.Object,
                _mockServicioUsuarios.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarClientesListadoCasoDeUso(
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                _mockVentaRepositorio.Object,
                _mockServicioUsuarios.Object,
                _mockServicioCatalogos.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_SinClientes_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarClientesListadoRequest { Pagina = 1, TamanoPagina = 10 };

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<(List<ClienteEntidad>, int)>((new List<ClienteEntidad>(), 0)));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Clientes);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRegistrarErrorYRelanzar()
    {
        var request = new ConsultarClientesListadoRequest { Pagina = 1, TamanoPagina = 10 };

        _mockClienteRepositorio
            .Setup(r => r.ConsultarConIntervinienteAsync(
                It.IsAny<ConsultarClientesFiltros>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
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
