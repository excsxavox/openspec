using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Seguridad;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="SeguridadGrpcClient"/>.
/// </summary>
public class SeguridadGrpcClientPruebasUnitarias
{
    private readonly Mock<SeguridadGrpc.SeguridadGrpcClient> _mockClienteGrpc;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly SeguridadGrpcClient _cliente;

    public SeguridadGrpcClientPruebasUnitarias()
    {
        _mockClienteGrpc = new Mock<SeguridadGrpc.SeguridadGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        _cliente = new SeguridadGrpcClient(_mockClienteGrpc.Object, _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new SeguridadGrpcClient(null!, _mockLogger.Object));
        Assert.Equal("cliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new SeguridadGrpcClient(_mockClienteGrpc.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var cliente = new SeguridadGrpcClient(_mockClienteGrpc.Object, _mockLogger.Object);
        Assert.NotNull(cliente);
    }

    #endregion

    #region EncriptarAsync

    [Fact]
    public async Task EncriptarAsync_Exitoso_DeberiaRetornarDatoEncriptado()
    {
        const string datoPlano = "dato-secreto";
        const string proposito = "test";
        const string datoEncriptado = "encrypted-value";
        var respuestaGrpc = new EncriptarRespuesta
        {
            Exito = true,
            DatoEncriptado = datoEncriptado
        };

        _mockClienteGrpc
            .Setup(c => c.EncriptarAsync(
                It.IsAny<EncriptarSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<EncriptarRespuesta>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.EncriptarAsync(datoPlano, proposito);

        Assert.Equal(datoEncriptado, resultado);
    }

    [Fact]
    public async Task EncriptarAsync_ConDatoPlanoVacio_DeberiaLanzarArgumentException()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _cliente.EncriptarAsync("", "proposito"));
        Assert.Equal("datoPlano", ex.ParamName);
    }

    [Fact]
    public async Task EncriptarAsync_ConPropositoVacio_DeberiaLanzarArgumentException()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _cliente.EncriptarAsync("dato", ""));
        Assert.Equal("proposito", ex.ParamName);
    }

    [Fact]
    public async Task EncriptarAsync_ConRpcException_DeberiaLoggearYPropagarExcepcion()
    {
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error servidor"));

        _mockClienteGrpc
            .Setup(c => c.EncriptarAsync(
                It.IsAny<EncriptarSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<EncriptarRespuesta>(
                Task.FromException<EncriptarRespuesta>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _cliente.EncriptarAsync("dato", "proposito"));

        Assert.Same(rpcException, ex);
        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al encriptar dato",
                It.Is<Exception>(e => e == rpcException),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("Proposito") && d.ContainsKey("Status"))),
            Times.Once);
    }

    #endregion

    #region DesencriptarAsync

    [Fact]
    public async Task DesencriptarAsync_Exitoso_DeberiaRetornarDatoPlano()
    {
        const string datoEncriptado = "encrypted";
        const string proposito = "test";
        const string datoPlano = "dato-plano";
        var respuestaGrpc = new DesencriptarRespuesta
        {
            Exito = true,
            DatoPlano = datoPlano
        };

        _mockClienteGrpc
            .Setup(c => c.DesencriptarAsync(
                It.IsAny<DesencriptarSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<DesencriptarRespuesta>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.DesencriptarAsync(datoEncriptado, proposito);

        Assert.Equal(datoPlano, resultado);
    }

    [Fact]
    public async Task DesencriptarAsync_ConDatoEncriptadoVacio_DeberiaLanzarArgumentException()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _cliente.DesencriptarAsync("", "proposito"));
        Assert.Equal("datoEncriptado", ex.ParamName);
    }

    [Fact]
    public async Task DesencriptarAsync_ConRpcException_DeberiaLoggearYPropagarExcepcion()
    {
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error"));

        _mockClienteGrpc
            .Setup(c => c.DesencriptarAsync(
                It.IsAny<DesencriptarSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<DesencriptarRespuesta>(
                Task.FromException<DesencriptarRespuesta>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _cliente.DesencriptarAsync("enc", "proposito"));

        Assert.Same(rpcException, ex);
        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al desencriptar dato",
                It.Is<Exception>(e => e == rpcException),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region ObtenerClavePublicaRSAAsync

    [Fact]
    public async Task ObtenerClavePublicaRSAAsync_Exitoso_DeberiaRetornarClave()
    {
        const string clavePublica = "clave-rsa-publica";
        var respuestaGrpc = new ObtenerClavePublicaRSARespuesta
        {
            Exito = true,
            ClavePublica = clavePublica
        };

        _mockClienteGrpc
            .Setup(c => c.ObtenerClavePublicaRSAAsync(
                It.IsAny<ObtenerClavePublicaRSASolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerClavePublicaRSARespuesta>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerClavePublicaRSAAsync();

        Assert.Equal(clavePublica, resultado);
    }

    [Fact]
    public async Task ObtenerClavePublicaRSAAsync_ConRpcException_DeberiaLoggearYPropagarExcepcion()
    {
        var rpcException = new RpcException(new Status(StatusCode.Unavailable, "Servicio no disponible"));

        _mockClienteGrpc
            .Setup(c => c.ObtenerClavePublicaRSAAsync(
                It.IsAny<ObtenerClavePublicaRSASolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerClavePublicaRSARespuesta>(
                Task.FromException<ObtenerClavePublicaRSARespuesta>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _cliente.ObtenerClavePublicaRSAAsync());

        Assert.Same(rpcException, ex);
        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al obtener clave pública RSA",
                It.Is<Exception>(e => e == rpcException),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region DesencriptarRSAAsync

    [Fact]
    public async Task DesencriptarRSAAsync_Exitoso_DeberiaRetornarDatoPlano()
    {
        const string datoCifrado = "cifrado-rsa";
        const string datoPlano = "dato-plano";
        var respuestaGrpc = new DesencriptarRSARespuesta
        {
            Exito = true,
            DatoPlano = datoPlano
        };

        _mockClienteGrpc
            .Setup(c => c.DesencriptarRSAAsync(
                It.IsAny<DesencriptarRSASolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<DesencriptarRSARespuesta>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.DesencriptarRSAAsync(datoCifrado);

        Assert.Equal(datoPlano, resultado);
    }

    [Fact]
    public async Task DesencriptarRSAAsync_ConDatoCifradoVacio_DeberiaLanzarArgumentException()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _cliente.DesencriptarRSAAsync(""));
        Assert.Equal("datoCifradoRSA", ex.ParamName);
    }

    [Fact]
    public async Task DesencriptarRSAAsync_ConRpcException_DeberiaLoggearYPropagarExcepcion()
    {
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error RSA"));

        _mockClienteGrpc
            .Setup(c => c.DesencriptarRSAAsync(
                It.IsAny<DesencriptarRSASolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<DesencriptarRSARespuesta>(
                Task.FromException<DesencriptarRSARespuesta>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _cliente.DesencriptarRSAAsync("cifrado"));

        Assert.Same(rpcException, ex);
        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al desencriptar dato con RSA",
                It.Is<Exception>(e => e == rpcException),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion
}
