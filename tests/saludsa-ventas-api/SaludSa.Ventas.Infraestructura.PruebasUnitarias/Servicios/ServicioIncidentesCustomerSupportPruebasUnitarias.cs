using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioIncidentesCustomerSupport"/>.
/// </summary>
public class ServicioIncidentesCustomerSupportPruebasUnitarias
{
    private readonly Mock<IConexionExternaGrpcClient> _mockGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioIncidentesCustomerSupportPruebasUnitarias()
    {
        _mockGrpcClient = new Mock<IConexionExternaGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ServicioIncidentesCustomerSupport CrearServicio(
        IConexionExternaGrpcClient? client = null,
        ILoggerPort? logger = null)
    {
        return new ServicioIncidentesCustomerSupport(
            client ?? new Mock<IConexionExternaGrpcClient>().Object,
            logger ?? new Mock<ILoggerPort>().Object);
    }

    [Fact]
    public void Constructor_ConConexionExternaGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioIncidentesCustomerSupport(null!, _mockLogger.Object));
        Assert.Equal("conexionExternaGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioIncidentesCustomerSupport(_mockGrpcClient.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerIncidentesAsync_ConIdClienteVacio_DeberiaRetornarListaVacia()
    {
        var servicio = CrearServicio(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerIncidentesAsync(string.Empty);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockGrpcClient.Verify(
            x => x.ObtenerIncidentesCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerIncidentesAsync_CuandoRespuestaNoExitosa_DeberiaRetornarListaVacia()
    {
        _mockGrpcClient
            .Setup(x => x.ObtenerIncidentesCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerIncidentesCustomerSupportResponse { Exito = false, Mensaje = "Error" });

        var servicio = CrearServicio(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerIncidentesAsync("client-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerIncidentesAsync_CuandoRespuestaExitosaConIncidentes_DeberiaMapearYRetornarLista()
    {
        var incidente = new IncidenteCustomerSupportDto
        {
            Title = "Incidente test",
            Status = "Abierto",
            CompanyName = "Compañía"
        };
        var response = new ObtenerIncidentesCustomerSupportResponse { Exito = true };
        response.Incidentes.Add(incidente);

        _mockGrpcClient
            .Setup(x => x.ObtenerIncidentesCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var servicio = CrearServicio(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerIncidentesAsync("client-1");

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Incidente test", resultado[0].Title);
        Assert.Equal("Abierto", resultado[0].Status);
        Assert.Equal("Compañía", resultado[0].CompanyName);
    }

    [Fact]
    public async Task ObtenerIncidentesAsync_CuandoGrpcLanzaExcepcion_DeberiaRetornarListaVacia()
    {
        _mockGrpcClient
            .Setup(x => x.ObtenerIncidentesCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("gRPC error"));

        var servicio = CrearServicio(_mockGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerIncidentesAsync("client-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }
}
