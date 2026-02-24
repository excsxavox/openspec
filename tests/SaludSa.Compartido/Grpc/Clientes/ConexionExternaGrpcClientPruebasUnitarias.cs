using Grpc.Core;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="ConexionExternaGrpcClient"/>.
/// </summary>
public class ConexionExternaGrpcClientPruebasUnitarias
{
    private readonly Mock<ConexionExternaGrpc.ConexionExternaGrpcClient> _mockClienteGrpc;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConexionExternaGrpcClient _cliente;

    public ConexionExternaGrpcClientPruebasUnitarias()
    {
        _mockClienteGrpc = new Mock<ConexionExternaGrpc.ConexionExternaGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        _cliente = new ConexionExternaGrpcClient(_mockClienteGrpc.Object, _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaGrpcClient(null!, _mockLogger.Object));
        Assert.Equal("cliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaGrpcClient(_mockClienteGrpc.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        // Act
        var cliente = new ConexionExternaGrpcClient(_mockClienteGrpc.Object, _mockLogger.Object);

        // Assert
        Assert.NotNull(cliente);
    }

    #endregion

    #region ObtenerDependientesAsync

    [Fact]
    public async Task ObtenerDependientesAsync_ConNumeroCertificadoValido_DeberiaRetornarRespuesta()
    {
        // Arrange
        const string numeroCertificado = "CERT-123";
        var respuestaEsperada = new ObtenerDependientesResponse
        {
            Exito = true,
            Mensaje = "Dependientes obtenidos exitosamente"
        };
        respuestaEsperada.Dependientes.Add(new DependienteDto
        {
            DependentId = 1,
            Identification = "1234567890",
            Names = "Juan",
            Surnames = "Pérez"
        });

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(
                It.Is<ObtenerDependientesRequest>(r => r.NumeroCertificado == numeroCertificado),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerDependientesResponse>(
                Task.FromResult(respuestaEsperada),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        // Act
        var resultado = await _cliente.ObtenerDependientesAsync(numeroCertificado);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Single(resultado.Dependientes);
        Assert.Equal(1, resultado.Dependientes[0].DependentId);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRpcException_DeberiaLoggearYLanzarErrorOperacionException()
    {
        // Arrange
        const string numeroCertificado = "CERT-123";
        var rpcException = new RpcException(new Status(StatusCode.NotFound, "No encontrado"));

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(
                It.IsAny<ObtenerDependientesRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerDependientesResponse>(
                Task.FromException<ObtenerDependientesResponse>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.ObtenerDependientesAsync(numeroCertificado));

        Assert.NotNull(ex.InnerException);
        Assert.Equal(rpcException, ex.InnerException);
        Assert.Equal(StatusCode.NotFound, ((RpcException)ex.InnerException).StatusCode);
        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al obtener dependientes",
                It.Is<Exception>(e => e == rpcException),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("NumeroCertificado") &&
                    d.ContainsKey("Status") &&
                    d["NumeroCertificado"] == numeroCertificado)),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConExcepcionGenerica_DeberiaLoggearYLanzarErrorOperacionException()
    {
        // Arrange
        const string numeroCertificado = "CERT-123";
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(
                It.IsAny<ObtenerDependientesRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerDependientesResponse>(
                Task.FromException<ObtenerDependientesResponse>(excepcion),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.ObtenerDependientesAsync(numeroCertificado));

        Assert.NotNull(ex.InnerException);
        Assert.Equal(excepcion, ex.InnerException);
        Assert.Equal("Error de conexión", ex.InnerException.Message);
        _mockLogger.Verify(
            l => l.Error(
                "Error inesperado al obtener dependientes desde gRPC",
                It.Is<Exception>(e => e == excepcion),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("NumeroCertificado") &&
                    d["NumeroCertificado"] == numeroCertificado)),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConCancellationToken_DeberiaPropagarCancelacion()
    {
        // Arrange
        const string numeroCertificado = "CERT-123";
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        var cancellationToken = cancellationTokenSource.Token;

        var cancelledException = new RpcException(new Status(StatusCode.Cancelled, "Operación cancelada"));
        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(
                It.IsAny<ObtenerDependientesRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerDependientesResponse>(
                Task.FromException<ObtenerDependientesResponse>(cancelledException),
                Task.FromResult(new Metadata()),
                () => cancelledException.Status,
                () => new Metadata(),
                () => { }));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.ObtenerDependientesAsync(numeroCertificado, cancellationToken));
        Assert.NotNull(ex.InnerException);
        Assert.IsType<RpcException>(ex.InnerException);
        Assert.Equal(StatusCode.Cancelled, ((RpcException)ex.InnerException).StatusCode);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConListaVacia_DeberiaRetornarRespuestaConListaVacia()
    {
        // Arrange
        const string numeroCertificado = "CERT-123";
        var respuestaEsperada = new ObtenerDependientesResponse
        {
            Exito = true,
            Mensaje = "No hay dependientes"
        };

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(
                It.IsAny<ObtenerDependientesRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerDependientesResponse>(
                Task.FromResult(respuestaEsperada),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        // Act
        var resultado = await _cliente.ObtenerDependientesAsync(numeroCertificado);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Dependientes);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConMultipleDependientes_DeberiaRetornarTodos()
    {
        // Arrange
        const string numeroCertificado = "CERT-123";
        var respuestaEsperada = new ObtenerDependientesResponse
        {
            Exito = true,
            Mensaje = "Dependientes obtenidos"
        };
        respuestaEsperada.Dependientes.Add(new DependienteDto { DependentId = 1, Names = "Juan" });
        respuestaEsperada.Dependientes.Add(new DependienteDto { DependentId = 2, Names = "María" });
        respuestaEsperada.Dependientes.Add(new DependienteDto { DependentId = 3, Names = "Pedro" });

        _mockClienteGrpc
            .Setup(c => c.ObtenerDependientesAsync(
                It.IsAny<ObtenerDependientesRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerDependientesResponse>(
                Task.FromResult(respuestaEsperada),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        // Act
        var resultado = await _cliente.ObtenerDependientesAsync(numeroCertificado);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(3, resultado.Dependientes.Count);
    }

    #endregion

    #region ObtenerPagosInstalmentosAsync

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConIdContratoValido_DeberiaRetornarRespuesta()
    {
        // Arrange
        const string idContrato = "CONTRACT-123";
        var respuestaEsperada = new ObtenerPagosInstalmentosResponse
        {
            Exito = true,
            Mensaje = "Pagos obtenidos exitosamente"
        };
        respuestaEsperada.Pagos = new PagosInstalmentosDto
        {
            Total = 1000.0,
            TotalPaid = 500.0,
            TotalCreditNote = 0.0
        };
        respuestaEsperada.Pagos.Installments.Add(new InstalmentoDto
        {
            PaymentInstallmentId = 1,
            ContractId = 123,
            PaymentInstallmentNumber = 1,
            InstallmentAmount = 500.0
        });

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(
                It.Is<ObtenerPagosInstalmentosRequest>(r => r.IdContrato == idContrato),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerPagosInstalmentosResponse>(
                Task.FromResult(respuestaEsperada),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        // Act
        var resultado = await _cliente.ObtenerPagosInstalmentosAsync(idContrato);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.NotNull(resultado.Pagos);
        Assert.Equal(1000.0, resultado.Pagos.Total);
        Assert.Single(resultado.Pagos.Installments);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRpcException_DeberiaLoggearYLanzarErrorOperacionException()
    {
        // Arrange
        const string idContrato = "CONTRACT-123";
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error interno"));

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(
                It.IsAny<ObtenerPagosInstalmentosRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerPagosInstalmentosResponse>(
                Task.FromException<ObtenerPagosInstalmentosResponse>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.ObtenerPagosInstalmentosAsync(idContrato));

        Assert.NotNull(ex.InnerException);
        Assert.Equal(rpcException, ex.InnerException);
        Assert.Equal(StatusCode.Internal, ((RpcException)ex.InnerException).StatusCode);
        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al obtener pagos",
                It.Is<Exception>(e => e == rpcException),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("IdContrato") &&
                    d.ContainsKey("Status") &&
                    d["IdContrato"] == idContrato)),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConExcepcionGenerica_DeberiaLoggearYLanzarErrorOperacionException()
    {
        // Arrange
        const string idContrato = "CONTRACT-123";
        var excepcion = new TimeoutException("Timeout de conexión");

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(
                It.IsAny<ObtenerPagosInstalmentosRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerPagosInstalmentosResponse>(
                Task.FromException<ObtenerPagosInstalmentosResponse>(excepcion),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.ObtenerPagosInstalmentosAsync(idContrato));

        Assert.NotNull(ex.InnerException);
        Assert.Equal(excepcion, ex.InnerException);
        Assert.Equal("Timeout de conexión", ex.InnerException.Message);
        _mockLogger.Verify(
            l => l.Error(
                "Error inesperado al obtener pagos desde gRPC",
                It.Is<Exception>(e => e == excepcion),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("IdContrato") &&
                    d["IdContrato"] == idContrato)),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConCancellationToken_DeberiaPropagarCancelacion()
    {
        // Arrange
        const string idContrato = "CONTRACT-123";
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        var cancellationToken = cancellationTokenSource.Token;

        var cancelledException = new RpcException(new Status(StatusCode.Cancelled, "Operación cancelada"));
        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(
                It.IsAny<ObtenerPagosInstalmentosRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerPagosInstalmentosResponse>(
                Task.FromException<ObtenerPagosInstalmentosResponse>(cancelledException),
                Task.FromResult(new Metadata()),
                () => cancelledException.Status,
                () => new Metadata(),
                () => { }));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.ObtenerPagosInstalmentosAsync(idContrato, cancellationToken));
        Assert.NotNull(ex.InnerException);
        Assert.IsType<RpcException>(ex.InnerException);
        Assert.Equal(StatusCode.Cancelled, ((RpcException)ex.InnerException).StatusCode);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConPagosVacios_DeberiaRetornarRespuestaConPagosVacios()
    {
        // Arrange
        const string idContrato = "CONTRACT-123";
        var respuestaEsperada = new ObtenerPagosInstalmentosResponse
        {
            Exito = true,
            Mensaje = "No hay pagos"
        };
        respuestaEsperada.Pagos = new PagosInstalmentosDto
        {
            Total = 0.0,
            TotalPaid = 0.0,
            TotalCreditNote = 0.0
        };

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(
                It.IsAny<ObtenerPagosInstalmentosRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerPagosInstalmentosResponse>(
                Task.FromResult(respuestaEsperada),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        // Act
        var resultado = await _cliente.ObtenerPagosInstalmentosAsync(idContrato);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.NotNull(resultado.Pagos);
        Assert.Equal(0.0, resultado.Pagos.Total);
        Assert.Empty(resultado.Pagos.Installments);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConMultipleInstalmentos_DeberiaRetornarTodos()
    {
        // Arrange
        const string idContrato = "CONTRACT-123";
        var respuestaEsperada = new ObtenerPagosInstalmentosResponse
        {
            Exito = true,
            Mensaje = "Pagos obtenidos"
        };
        respuestaEsperada.Pagos = new PagosInstalmentosDto
        {
            Total = 3000.0,
            TotalPaid = 1500.0,
            TotalCreditNote = 0.0
        };
        respuestaEsperada.Pagos.Installments.Add(new InstalmentoDto { PaymentInstallmentId = 1, InstallmentAmount = 500.0 });
        respuestaEsperada.Pagos.Installments.Add(new InstalmentoDto { PaymentInstallmentId = 2, InstallmentAmount = 500.0 });
        respuestaEsperada.Pagos.Installments.Add(new InstalmentoDto { PaymentInstallmentId = 3, InstallmentAmount = 500.0 });

        _mockClienteGrpc
            .Setup(c => c.ObtenerPagosInstalmentosAsync(
                It.IsAny<ObtenerPagosInstalmentosRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerPagosInstalmentosResponse>(
                Task.FromResult(respuestaEsperada),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        // Act
        var resultado = await _cliente.ObtenerPagosInstalmentosAsync(idContrato);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(3, resultado.Pagos.Installments.Count);
        Assert.Equal(3000.0, resultado.Pagos.Total);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConDiferentesStatusCodes_DeberiaLoggearCorrectamente()
    {
        // Arrange
        const string idContrato = "CONTRACT-123";
        var statusCodes = new[]
        {
            StatusCode.NotFound,
            StatusCode.PermissionDenied,
            StatusCode.Unavailable,
            StatusCode.DeadlineExceeded
        };

        foreach (var statusCode in statusCodes)
        {
            var rpcException = new RpcException(new Status(statusCode, $"Error {statusCode}"));

            _mockClienteGrpc
                .Setup(c => c.ObtenerPagosInstalmentosAsync(
                    It.IsAny<ObtenerPagosInstalmentosRequest>(),
                    It.IsAny<Metadata>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<CancellationToken>()))
                .Returns(new AsyncUnaryCall<ObtenerPagosInstalmentosResponse>(
                    Task.FromException<ObtenerPagosInstalmentosResponse>(rpcException),
                    Task.FromResult(new Metadata()),
                    () => rpcException.Status,
                    () => new Metadata(),
                    () => { }));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
                _cliente.ObtenerPagosInstalmentosAsync(idContrato));
            Assert.NotNull(ex.InnerException);
            Assert.Equal(rpcException, ex.InnerException);

            _mockLogger.Verify(
                l => l.Error(
                    "Error gRPC al obtener pagos",
                    It.Is<Exception>(e => e == rpcException),
                    It.Is<Dictionary<string, string>>(d =>
                        d.ContainsKey("Status") &&
                        d["Status"] == statusCode.ToString())),
                Times.Once);

            _mockClienteGrpc.Reset();
            _mockLogger.Reset();
        }
    }

    #endregion

    #region GenerarRequerimientoAsync

    [Fact]
    public async Task GenerarRequerimientoAsync_ConRequestValido_DeberiaRetornarRespuesta()
    {
        // Arrange
        var request = new GenerarRequerimientoRequest
        {
            CompanyId = "9",
            Identificacion = "1306753698",
            ClientId = "1",
            TypeRequirementId = "1",
            RequesterTypeId = "1",
            ContractId = "100",
            RelationshipRequester = "Titular",
            RequesterName = "Juan Perez",
            ContactPhone = "593999999999",
            Observation = "Observacion"
        };
        var respuestaEsperada = new GenerarRequerimientoResponse
        {
            Exito = true,
            Mensaje = "Requerimiento generado",
            Requerimiento = new GenerarRequerimientoDto { RequirementFlowEventId = 1 }
        };

        _mockClienteGrpc
            .Setup(c => c.GenerarRequerimientoAsync(
                It.Is<GenerarRequerimientoRequest>(r =>
                    r.CompanyId == request.CompanyId &&
                    r.Identificacion == request.Identificacion &&
                    r.ClientId == request.ClientId),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<GenerarRequerimientoResponse>(
                Task.FromResult(respuestaEsperada),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        // Act
        var resultado = await _cliente.GenerarRequerimientoAsync(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.NotNull(resultado.Requerimiento);
        Assert.Equal(1, resultado.Requerimiento.RequirementFlowEventId);
    }

    [Fact]
    public async Task GenerarRequerimientoAsync_ConRpcException_DeberiaLoggearYLanzarErrorOperacionException()
    {
        // Arrange
        var request = new GenerarRequerimientoRequest
        {
            CompanyId = "9",
            Identificacion = "1306753698",
            ClientId = "1",
            TypeRequirementId = "1"
        };
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error interno"));

        _mockClienteGrpc
            .Setup(c => c.GenerarRequerimientoAsync(
                It.IsAny<GenerarRequerimientoRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<GenerarRequerimientoResponse>(
                Task.FromException<GenerarRequerimientoResponse>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.GenerarRequerimientoAsync(request));

        Assert.NotNull(ex.InnerException);
        Assert.Equal(rpcException, ex.InnerException);
        Assert.Equal(StatusCode.Internal, ((RpcException)ex.InnerException).StatusCode);
        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al generar requerimiento",
                It.Is<Exception>(e => e == rpcException),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("IdCompania") &&
                    d.ContainsKey("Identificacion") &&
                    d.ContainsKey("ClientId") &&
                    d.ContainsKey("TypeRequirementId") &&
                    d.ContainsKey("Status") &&
                    d["IdCompania"] == request.CompanyId &&
                    d["Identificacion"] == request.Identificacion)),
            Times.Once);
    }

    [Fact]
    public async Task GenerarRequerimientoAsync_ConExcepcionGenerica_DeberiaLoggearYLanzarErrorOperacionException()
    {
        // Arrange
        var request = new GenerarRequerimientoRequest
        {
            CompanyId = "9",
            Identificacion = "1306753698",
            ClientId = "1",
            TypeRequirementId = "1"
        };
        var excepcion = new InvalidOperationException("Error inesperado");

        _mockClienteGrpc
            .Setup(c => c.GenerarRequerimientoAsync(
                It.IsAny<GenerarRequerimientoRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<GenerarRequerimientoResponse>(
                Task.FromException<GenerarRequerimientoResponse>(excepcion),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.GenerarRequerimientoAsync(request));

        Assert.NotNull(ex.InnerException);
        Assert.Equal(excepcion, ex.InnerException);
        Assert.Equal("Error inesperado", ex.InnerException.Message);
        _mockLogger.Verify(
            l => l.Error(
                "Error inesperado al generar requerimiento desde gRPC",
                It.Is<Exception>(e => e == excepcion),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("IdCompania") &&
                    d.ContainsKey("Identificacion") &&
                    d.ContainsKey("ClientId") &&
                    d.ContainsKey("TypeRequirementId") &&
                    d["IdCompania"] == request.CompanyId)),
            Times.Once);
    }

    #endregion
}
