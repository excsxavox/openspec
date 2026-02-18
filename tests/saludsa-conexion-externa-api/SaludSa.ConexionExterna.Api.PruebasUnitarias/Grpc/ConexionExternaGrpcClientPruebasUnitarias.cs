using Moq;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.ConexionExterna.Api.PruebasUnitarias.Grpc;

/// <summary>
/// Pruebas unitarias para <see cref="ConexionExternaGrpcClient"/>.
/// </summary>
public class ConexionExternaGrpcClientPruebasUnitarias
{
    private readonly Mock<ConexionExternaGrpc.ConexionExternaGrpcClient> _mockClienteGrpc;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConexionExternaGrpcClient _clienteGrpc;

    public ConexionExternaGrpcClientPruebasUnitarias()
    {
        _mockClienteGrpc = new Mock<ConexionExternaGrpc.ConexionExternaGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();

        _clienteGrpc = new ConexionExternaGrpcClient(
            _mockClienteGrpc.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaGrpcClient(null!, _mockLogger.Object));

        Assert.Equal("cliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaGrpcClient(_mockClienteGrpc.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRespuestaExitosa_DeberiaRetornarDependientes()
    {
        const string numeroCertificado = "CERT-123";
        var respuestaGrpc = new ObtenerDependientesResponse
        {
            Exito = true,
            Mensaje = "Dependientes obtenidos exitosamente"
        };
        respuestaGrpc.Dependientes.Add(new DependienteDto
        {
            DependentId = 1,
            Identification = "1234567890",
            IdentificationType = "C",
            Names = "Juan",
            Surnames = "Pérez",
            Birthdate = "01-01-2000",
            Relationship = "Hijo/a",
            Gender = "M",
            Age = 24
        });

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(
                It.Is<ObtenerDependientesRequest>(r => r.NumeroCertificado == numeroCertificado),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaGrpc);

        var resultado = await _clienteGrpc.ObtenerDependientesAsync(numeroCertificado);

        Assert.True(resultado.Exito);
        Assert.Single(resultado.Dependientes);
        Assert.Equal(1, resultado.Dependientes[0].DependentId);
        Assert.Equal("Juan", resultado.Dependientes[0].Names);
        Assert.Equal("1234567890", resultado.Dependientes[0].Identification);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRespuestaExitoFalse_DeberiaRetornarListaVaciaYLoguearWarning()
    {
        const string numeroCertificado = "CERT-123";
        var respuestaGrpc = new ObtenerDependientesResponse
        {
            Exito = false,
            Mensaje = "Error al obtener dependientes"
        };

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(It.IsAny<ObtenerDependientesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaGrpc);

        var resultado = await _clienteGrpc.ObtenerDependientesAsync(numeroCertificado);

        Assert.False(resultado.Exito);
        Assert.Empty(resultado.Dependientes);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRpcException_DeberiaPropagarExcepcionYLoguearError()
    {
        const string numeroCertificado = "CERT-123";
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error interno"));

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(It.IsAny<ObtenerDependientesRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(rpcException);

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _clienteGrpc.ObtenerDependientesAsync(numeroCertificado));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error gRPC al obtener dependientes")),
                It.IsAny<RpcException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConExcepcionGenerica_DeberiaPropagarExcepcionYLoguearError()
    {
        const string numeroCertificado = "CERT-123";
        var excepcion = new InvalidOperationException("Error inesperado");

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(It.IsAny<ObtenerDependientesRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _clienteGrpc.ObtenerDependientesAsync(numeroCertificado));

        Assert.Equal("Error inesperado", ex.Message);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error inesperado al obtener dependientes desde gRPC")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRespuestaExitosa_DeberiaRetornarPagos()
    {
        const string idContrato = "CONTRACT-123";
        var respuestaGrpc = new ObtenerPagosInstalmentosResponse
        {
            Exito = true,
            Mensaje = "Pagos obtenidos exitosamente",
            Pagos = new PagosInstalmentosDto
            {
                Total = 1000.0,
                TotalPaid = 500.0,
                TotalCreditNote = 0.0
            }
        };
        respuestaGrpc.Pagos.Installments.Add(new InstalmentoDto
        {
            PaymentInstallmentId = 1,
            ContractId = 123,
            PaymentInstallmentNumber = 1,
            DateToPay = "2024-01-01",
            CreatedDate = "2023-12-01",
            DatePaid = "2024-01-01",
            InstallmentAmount = 500.0,
            InstallmentStatusName = "Pagado"
        });

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(
                It.Is<ObtenerPagosInstalmentosRequest>(r => r.IdContrato == idContrato),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaGrpc);

        var resultado = await _clienteGrpc.ObtenerPagosInstalmentosAsync(idContrato);

        Assert.True(resultado.Exito);
        Assert.NotNull(resultado.Pagos);
        Assert.Equal(1000.0, resultado.Pagos.Total);
        Assert.Equal(500.0, resultado.Pagos.TotalPaid);
        Assert.Single(resultado.Pagos.Installments);
        Assert.Equal(1, resultado.Pagos.Installments[0].PaymentInstallmentId);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRespuestaExitoFalse_DeberiaRetornarNullYLoguearWarning()
    {
        const string idContrato = "CONTRACT-123";
        var respuestaGrpc = new ObtenerPagosInstalmentosResponse
        {
            Exito = false,
            Mensaje = "Error al obtener pagos"
        };

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(It.IsAny<ObtenerPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaGrpc);

        var resultado = await _clienteGrpc.ObtenerPagosInstalmentosAsync(idContrato);

        Assert.False(resultado.Exito);
        Assert.Null(resultado.Pagos);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConPagosNull_DeberiaRetornarRespuestaConPagosNull()
    {
        const string idContrato = "CONTRACT-123";
        var respuestaGrpc = new ObtenerPagosInstalmentosResponse
        {
            Exito = true,
            Mensaje = "Pagos obtenidos exitosamente",
            Pagos = null
        };

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(It.IsAny<ObtenerPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaGrpc);

        var resultado = await _clienteGrpc.ObtenerPagosInstalmentosAsync(idContrato);

        Assert.True(resultado.Exito);
        Assert.Null(resultado.Pagos);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRpcException_DeberiaPropagarExcepcionYLoguearError()
    {
        const string idContrato = "CONTRACT-123";
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error interno"));

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(It.IsAny<ObtenerPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(rpcException);

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _clienteGrpc.ObtenerPagosInstalmentosAsync(idContrato));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error gRPC al obtener pagos")),
                It.IsAny<RpcException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConExcepcionGenerica_DeberiaPropagarExcepcionYLoguearError()
    {
        const string idContrato = "CONTRACT-123";
        var excepcion = new InvalidOperationException("Error inesperado");

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(It.IsAny<ObtenerPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _clienteGrpc.ObtenerPagosInstalmentosAsync(idContrato));

        Assert.Equal("Error inesperado", ex.Message);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error inesperado al obtener pagos desde gRPC")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
