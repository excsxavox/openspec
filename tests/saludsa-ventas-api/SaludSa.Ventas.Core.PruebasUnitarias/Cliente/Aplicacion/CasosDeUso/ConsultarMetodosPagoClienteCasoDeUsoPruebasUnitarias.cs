using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarMetodosPagoClienteCasoDeUso.
/// </summary>
public class ConsultarMetodosPagoClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IMetodoPagoClienteRepositorio> _mockRepositorio;
    private readonly Mock<ISeguridadGrpcClient> _mockSeguridadGrpcClient;
    private readonly Mock<ILogger<ConsultarMetodosPagoClienteCasoDeUso>> _mockLogger;
    private readonly ConsultarMetodosPagoClienteCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias para ConsultarMetodosPagoClienteCasoDeUso.
    /// </summary>
    public ConsultarMetodosPagoClienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IMetodoPagoClienteRepositorio>();
        _mockSeguridadGrpcClient = new Mock<ISeguridadGrpcClient>();
        _mockLogger = new Mock<ILogger<ConsultarMetodosPagoClienteCasoDeUso>>();
        _casoDeUso = new ConsultarMetodosPagoClienteCasoDeUso(
            _mockRepositorio.Object,
            _mockSeguridadGrpcClient.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarMetodosPagoClienteCasoDeUso(null!, _mockSeguridadGrpcClient.Object, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSeguridadGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarMetodosPagoClienteCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("seguridadGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarMetodosPagoClienteCasoDeUso(_mockRepositorio.Object, _mockSeguridadGrpcClient.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodosPagoVacios_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarMetodosPagoClienteRequest
        {
            IdClientes = Guid.NewGuid(),
            Activo = true
        };

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarMetodosPagoClienteFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Empty(resultado.Valor.MetodosPago);
    }

    [Fact]
    public async Task EjecutarAsync_ConMetodosPagoExistentes_DeberiaRetornarExito()
    {
        var idCliente = Guid.NewGuid();
        var request = new ConsultarMetodosPagoClienteRequest
        {
            IdClientes = idCliente,
            Activo = true
        };

        var metodoPago = new MetodoPagoCliente
        {
            IdMetodosPago = Guid.NewGuid(),
            IdClientes = idCliente,
            IdCatTipoMetodoPago = "TRANSFERENCIA_BANCARIA",
            InformacionMetodoPago = "{}",
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = "test"
        };

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarMetodosPagoClienteFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente> { metodoPago });

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Single(resultado.Valor.MetodosPago);
    }
}
