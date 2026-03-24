using Grpc.Core;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Seguridad;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="SeguridadGrpcClient"/>.
/// </summary>
public class SeguridadGrpcClientPruebasUnitarias
{
    private readonly Mock<SeguridadGrpc.SeguridadGrpcClient> _mockCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly SeguridadGrpcClient _cliente;

    public SeguridadGrpcClientPruebasUnitarias()
    {
        _mockCliente = new Mock<SeguridadGrpc.SeguridadGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        _cliente = new SeguridadGrpcClient(_mockCliente.Object, _mockLogger.Object);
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
            new SeguridadGrpcClient(_mockCliente.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region EncriptarAsync - Validación de argumentos

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EncriptarAsync_ConDatoPlanoVacio_DeberiaLanzarArgumentException(string? datoPlano)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _cliente.EncriptarAsync(datoPlano!, "proposito"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EncriptarAsync_ConPropositoVacio_DeberiaLanzarArgumentException(string? proposito)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _cliente.EncriptarAsync("dato", proposito!));
    }

    [Fact]
    public async Task EncriptarAsync_ConRespuestaExitosa_DeberiaRetornarDatoEncriptado()
    {
        const string datoPlano = "secreto";
        const string proposito = "test";
        const string datoEncriptadoEsperado = "encrypted";

        var respuesta = new EncriptarRespuesta
        {
            Exito = true,
            DatoEncriptado = datoEncriptadoEsperado
        };

        _mockCliente
            .Setup(c => c.EncriptarAsync(
                It.IsAny<EncriptarSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<EncriptarRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.EncriptarAsync(datoPlano, proposito);

        Assert.Equal(datoEncriptadoEsperado, resultado);
    }

    [Fact]
    public async Task EncriptarAsync_ConRpcException_DeberiaLoggearYLanzarErrorOperacion()
    {
        const string proposito = "p";
        var rpcEx = new RpcException(new Status(StatusCode.Internal, "Error"));

        _mockCliente
            .Setup(c => c.EncriptarAsync(
                It.IsAny<EncriptarSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<EncriptarRespuesta>(
                Task.FromException<EncriptarRespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.EncriptarAsync("dato", proposito));

        Assert.Same(rpcEx, ex.InnerException);
        Assert.Equal(StatusCode.Internal, rpcEx.Status.StatusCode);

        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al encriptar dato",
                It.Is<Exception>(e => e == rpcEx),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("Proposito") && d.ContainsKey("Status"))),
            Times.Once);
    }

    #endregion

    #region DesencriptarAsync

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task DesencriptarAsync_ConDatoEncriptadoVacio_DeberiaLanzarArgumentException(string? datoEncriptado)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _cliente.DesencriptarAsync(datoEncriptado!, "proposito"));
    }

    [Fact]
    public async Task DesencriptarAsync_ConRespuestaExitosa_DeberiaRetornarDatoPlano()
    {
        const string datoPlanoEsperado = "plano";
        var respuesta = new DesencriptarRespuesta
        {
            Exito = true,
            DatoPlano = datoPlanoEsperado
        };

        _mockCliente
            .Setup(c => c.DesencriptarAsync(
                It.IsAny<DesencriptarSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<DesencriptarRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.DesencriptarAsync("encrypted", "proposito");

        Assert.Equal(datoPlanoEsperado, resultado);
    }

    [Fact]
    public async Task DesencriptarAsync_ConRpcException_DeberiaLoggearYLanzarErrorOperacion()
    {
        const string proposito = "p";
        var rpcEx = new RpcException(new Status(StatusCode.Unavailable, "Fallo red"));

        _mockCliente
            .Setup(c => c.DesencriptarAsync(
                It.IsAny<DesencriptarSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<DesencriptarRespuesta>(
                Task.FromException<DesencriptarRespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.DesencriptarAsync("encrypted", proposito));

        Assert.Same(rpcEx, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al desencriptar dato",
                It.Is<Exception>(e => e == rpcEx),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("Proposito") && d.ContainsKey("Status"))),
            Times.Once);
    }

    #endregion

    #region ObtenerClavePublicaRSAAsync

    [Fact]
    public async Task ObtenerClavePublicaRSAAsync_ConRespuestaExitosa_DeberiaRetornarClave()
    {
        const string claveEsperada = "-----BEGIN PUBLIC KEY-----";
        var respuesta = new ObtenerClavePublicaRSARespuesta
        {
            Exito = true,
            ClavePublica = claveEsperada
        };

        _mockCliente
            .Setup(c => c.ObtenerClavePublicaRSAAsync(
                It.IsAny<ObtenerClavePublicaRSASolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerClavePublicaRSARespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerClavePublicaRSAAsync();

        Assert.Equal(claveEsperada, resultado);
    }

    [Fact]
    public async Task ObtenerClavePublicaRSAAsync_ConRpcException_DeberiaLoggearYLanzarErrorOperacion()
    {
        var rpcEx = new RpcException(new Status(StatusCode.Internal, "Error clave"));

        _mockCliente
            .Setup(c => c.ObtenerClavePublicaRSAAsync(
                It.IsAny<ObtenerClavePublicaRSASolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerClavePublicaRSARespuesta>(
                Task.FromException<ObtenerClavePublicaRSARespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.ObtenerClavePublicaRSAAsync());

        Assert.Same(rpcEx, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al obtener clave pública RSA",
                It.Is<Exception>(e => e == rpcEx),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Status"))),
            Times.Once);
    }

    #endregion

    #region DesencriptarRSAAsync

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task DesencriptarRSAAsync_ConDatoCifradoVacio_DeberiaLanzarArgumentException(string? datoCifrado)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _cliente.DesencriptarRSAAsync(datoCifrado!));
    }

    [Fact]
    public async Task DesencriptarRSAAsync_ConRespuestaExitosa_DeberiaRetornarDatoPlano()
    {
        const string datoPlanoEsperado = "plano";
        var respuesta = new DesencriptarRSARespuesta
        {
            Exito = true,
            DatoPlano = datoPlanoEsperado
        };

        _mockCliente
            .Setup(c => c.DesencriptarRSAAsync(
                It.IsAny<DesencriptarRSASolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<DesencriptarRSARespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.DesencriptarRSAAsync("cifrado");

        Assert.Equal(datoPlanoEsperado, resultado);
    }

    [Fact]
    public async Task DesencriptarRSAAsync_ConRpcException_DeberiaLoggearYLanzarErrorOperacion()
    {
        var rpcEx = new RpcException(new Status(StatusCode.PermissionDenied, "Denegado"));

        _mockCliente
            .Setup(c => c.DesencriptarRSAAsync(
                It.IsAny<DesencriptarRSASolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<DesencriptarRSARespuesta>(
                Task.FromException<DesencriptarRSARespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.DesencriptarRSAAsync("cifrado"));

        Assert.Same(rpcEx, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al desencriptar dato con RSA",
                It.Is<Exception>(e => e == rpcEx),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Status"))),
            Times.Once);
    }

    #endregion
}
