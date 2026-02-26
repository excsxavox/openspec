using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioControlCalidadCustomerSupport"/>.
/// </summary>
public class ServicioControlCalidadCustomerSupportPruebasUnitarias
{
    private readonly Mock<IConexionExternaGrpcClient> _mockGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioControlCalidadCustomerSupportPruebasUnitarias()
    {
        _mockGrpcClient = new Mock<IConexionExternaGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ServicioControlCalidadCustomerSupport CrearServicio(
        IConexionExternaGrpcClient? client = null,
        ILoggerPort? logger = null)
    {
        return new ServicioControlCalidadCustomerSupport(
            client ?? new Mock<IConexionExternaGrpcClient>().Object,
            logger ?? new Mock<ILoggerPort>().Object);
    }

    [Fact]
    public void Constructor_ConConexionExternaGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioControlCalidadCustomerSupport(null!, _mockLogger.Object));
        Assert.Equal("conexionExternaGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioControlCalidadCustomerSupport(_mockGrpcClient.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerControlCalidadAsync_ConIdClienteVacio_DeberiaRetornarListaVacia()
    {
        var servicio = CrearServicio(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerControlCalidadAsync(string.Empty);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockGrpcClient.Verify(
            x => x.ObtenerControlCalidadCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerControlCalidadAsync_CuandoRespuestaNoExitosa_DeberiaRetornarListaVacia()
    {
        _mockGrpcClient
            .Setup(x => x.ObtenerControlCalidadCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerControlCalidadCustomerSupportResponse { Exito = false, Mensaje = "Error" });

        var servicio = CrearServicio(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerControlCalidadAsync("client-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerControlCalidadAsync_CuandoRespuestaExitosaConRegistros_DeberiaMapearYRetornarLista()
    {
        var registro = new ControlCalidadCustomerSupportDto
        {
            Title = "Registro test",
            CompanyName = "Compañía",
            PlanName = "Plan"
        };
        var response = new ObtenerControlCalidadCustomerSupportResponse { Exito = true };
        response.Registros.Add(registro);

        _mockGrpcClient
            .Setup(x => x.ObtenerControlCalidadCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var servicio = CrearServicio(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerControlCalidadAsync("client-1");

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Registro test", resultado[0].Title);
        Assert.Equal("Compañía", resultado[0].CompanyName);
        Assert.Equal("Plan", resultado[0].PlanName);
    }

    [Fact]
    public async Task ObtenerControlCalidadAsync_CuandoGrpcLanzaExcepcion_DeberiaRetornarListaVacia()
    {
        _mockGrpcClient
            .Setup(x => x.ObtenerControlCalidadCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("gRPC error"));

        var servicio = CrearServicio(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerControlCalidadAsync("client-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }
}
