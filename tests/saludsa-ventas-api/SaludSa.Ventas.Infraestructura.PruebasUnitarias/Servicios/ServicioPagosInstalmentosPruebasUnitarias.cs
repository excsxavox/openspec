using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioPagosInstalmentos"/>.
/// </summary>
public class ServicioPagosInstalmentosPruebasUnitarias
{
    private readonly Mock<IConexionExternaGrpcClient> _mockConexionExternaGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioPagosInstalmentosPruebasUnitarias()
    {
        _mockConexionExternaGrpcClient = new Mock<IConexionExternaGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ServicioPagosInstalmentos CrearServicio(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort logger)
    {
        return new ServicioPagosInstalmentos(conexionExternaGrpcClient, logger);
    }

    [Fact]
    public void Constructor_ConConexionExternaGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(null!, _mockLogger.Object));

        Assert.Equal("conexionExternaGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(_mockConexionExternaGrpcClient.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConIdContratoVacio_DeberiaRetornarNullYLoguearWarning()
    {
        var servicio = CrearServicio(
            _mockConexionExternaGrpcClient.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("   ");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("ID de contrato vacío")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdContrato"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRespuestaExitosa_DeberiaRetornarPagosInstalmentos()
    {
        const string idContrato = "CONTRACT-123";
        var pagosEsperados = new PagosInstalmentosExternoDto
        {
            Total = 1000m,
            TotalPaid = 500m,
            TotalCreditNote = 0m,
            Installments = new List<InstalmentoExternoDto>
            {
                new()
                {
                    PaymentInstallmentId = 1,
                    ContractId = 123,
                    PaymentInstallmentNumber = 1,
                    InstallmentAmount = 500m,
                    InstallmentStatusName = "Pagado"
                }
            }
        };

        _mockConexionExternaGrpcClient
            .Setup(c => c.ObtenerPagosInstalmentosAsync(idContrato, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagosEsperados);

        var servicio = CrearServicio(
            _mockConexionExternaGrpcClient.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync(idContrato);

        Assert.NotNull(resultado);
        Assert.Equal(1000m, resultado.Total);
        Assert.Equal(500m, resultado.TotalPaid);
        Assert.Single(resultado.Installments);
        _mockConexionExternaGrpcClient.Verify(
            c => c.ObtenerPagosInstalmentosAsync(idContrato, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConNull_DeberiaRetornarNull()
    {
        const string idContrato = "CONTRACT-123";
        _mockConexionExternaGrpcClient
            .Setup(c => c.ObtenerPagosInstalmentosAsync(idContrato, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PagosInstalmentosExternoDto?)null);

        var servicio = CrearServicio(
            _mockConexionExternaGrpcClient.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync(idContrato);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConExcepcion_DeberiaRetornarNullYLoguearError()
    {
        const string idContrato = "CONTRACT-123";
        _mockConexionExternaGrpcClient
            .Setup(c => c.ObtenerPagosInstalmentosAsync(idContrato, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var servicio = CrearServicio(
            _mockConexionExternaGrpcClient.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync(idContrato);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error inesperado al consultar pagos desde API de conexión externa vía gRPC")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
