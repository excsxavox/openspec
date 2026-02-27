using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioCitasCustomerSupport"/>.
/// </summary>
public class ServicioCitasCustomerSupportPruebasUnitarias
{
    private readonly Mock<IConexionExternaGrpcClient> _mockGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioCitasCustomerSupportPruebasUnitarias()
    {
        _mockGrpcClient = new Mock<IConexionExternaGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConConexionExternaGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioCitasCustomerSupport(null!, _mockLogger.Object));
        Assert.Equal("conexionExternaGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioCitasCustomerSupport(_mockGrpcClient.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerCitasAsync_ConIdClienteVacio_DeberiaRetornarListaVacia()
    {
        var servicio = new ServicioCitasCustomerSupport(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCitasAsync(string.Empty);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockGrpcClient.Verify(
            x => x.ObtenerCitasCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerCitasAsync_ConIdClienteNull_DeberiaRetornarListaVacia()
    {
        var servicio = new ServicioCitasCustomerSupport(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCitasAsync(null!);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerCitasAsync_CuandoRespuestaNoExitosa_DeberiaRetornarListaVacia()
    {
        _mockGrpcClient
            .Setup(x => x.ObtenerCitasCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerCitasCustomerSupportResponse { Exito = false, Mensaje = "Error" });

        var servicio = new ServicioCitasCustomerSupport(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCitasAsync("client-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerCitasAsync_CuandoRespuestaExitosaConCitas_DeberiaMapearYRetornarLista()
    {
        var cita = new CitaCustomerSupportDto
        {
            Title = "Cita test",
            PatientName = "Paciente",
            CompanyName = "Compania"
        };
        var response = new ObtenerCitasCustomerSupportResponse { Exito = true };
        response.Citas.Add(cita);

        _mockGrpcClient
            .Setup(x => x.ObtenerCitasCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var servicio = new ServicioCitasCustomerSupport(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCitasAsync("client-1");

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Cita test", resultado[0].Title);
        Assert.Equal("Paciente", resultado[0].PatientName);
        Assert.Equal("Compania", resultado[0].CompanyName);
    }

    [Fact]
    public async Task ObtenerCitasAsync_CuandoGrpcLanzaExcepcion_DeberiaRetornarListaVacia()
    {
        _mockGrpcClient
            .Setup(x => x.ObtenerCitasCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("gRPC error"));

        var servicio = new ServicioCitasCustomerSupport(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCitasAsync("client-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }
}
