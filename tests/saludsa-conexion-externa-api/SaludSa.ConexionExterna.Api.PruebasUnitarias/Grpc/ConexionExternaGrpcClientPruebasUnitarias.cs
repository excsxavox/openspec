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

        Assert.Single(resultado);
        Assert.Equal(1, resultado[0].Dependent_id);
        Assert.Equal("Juan", resultado[0].Names);
        Assert.Equal("1234567890", resultado[0].Identification);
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

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Error al obtener dependientes desde gRPC")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("NumeroCertificado"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRpcException_DeberiaRetornarListaVaciaYLoguearError()
    {
        const string numeroCertificado = "CERT-123";
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error interno"));

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(It.IsAny<ObtenerDependientesRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(rpcException);

        var resultado = await _clienteGrpc.ObtenerDependientesAsync(numeroCertificado);

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error gRPC al obtener dependientes")),
                It.IsAny<RpcException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConExcepcionGenerica_DeberiaRetornarListaVaciaYLoguearError()
    {
        const string numeroCertificado = "CERT-123";
        var excepcion = new InvalidOperationException("Error inesperado");

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(It.IsAny<ObtenerDependientesRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var resultado = await _clienteGrpc.ObtenerDependientesAsync(numeroCertificado);

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error inesperado al obtener dependientes desde gRPC")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConBirthdateVacio_DeberiaRetornarNullEnBirthdate()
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
            Birthdate = string.Empty,
            Relationship = "Hijo/a",
            Gender = "M",
            Age = 24
        });

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(It.IsAny<ObtenerDependientesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaGrpc);

        var resultado = await _clienteGrpc.ObtenerDependientesAsync(numeroCertificado);

        Assert.Single(resultado);
        Assert.Null(resultado[0].Birthdate);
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

        Assert.NotNull(resultado);
        Assert.Equal(1000m, resultado.Total);
        Assert.Equal(500m, resultado.TotalPaid);
        Assert.Single(resultado.Installments);
        Assert.Equal(1, resultado.Installments[0].PaymentInstallmentId);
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

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Error al obtener pagos desde gRPC")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdContrato"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConPagosNull_DeberiaRetornarNullYLoguearWarning()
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

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Error al obtener pagos desde gRPC")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdContrato"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRpcException_DeberiaRetornarNullYLoguearError()
    {
        const string idContrato = "CONTRACT-123";
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error interno"));

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(It.IsAny<ObtenerPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(rpcException);

        var resultado = await _clienteGrpc.ObtenerPagosInstalmentosAsync(idContrato);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error gRPC al obtener pagos")),
                It.IsAny<RpcException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConExcepcionGenerica_DeberiaRetornarNullYLoguearError()
    {
        const string idContrato = "CONTRACT-123";
        var excepcion = new InvalidOperationException("Error inesperado");

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(It.IsAny<ObtenerPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var resultado = await _clienteGrpc.ObtenerPagosInstalmentosAsync(idContrato);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error inesperado al obtener pagos desde gRPC")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConFechasVacias_DeberiaRetornarNullEnFechas()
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
            DateToPay = string.Empty,
            CreatedDate = string.Empty,
            DatePaid = string.Empty,
            InstallmentAmount = 500.0,
            InstallmentStatusName = "Pagado"
        });

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(It.IsAny<ObtenerPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaGrpc);

        var resultado = await _clienteGrpc.ObtenerPagosInstalmentosAsync(idContrato);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Installments);
        Assert.Null(resultado.Installments[0].DateToPay);
        Assert.Null(resultado.Installments[0].CreatedDate);
        Assert.Null(resultado.Installments[0].DatePaid);
    }
}
