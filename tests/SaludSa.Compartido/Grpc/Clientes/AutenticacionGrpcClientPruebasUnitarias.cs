using Grpc.Core;
using Moq;
using SaludSa.Autenticacion.Api.Grpc;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="AutenticacionGrpcClient"/>.
/// </summary>
public class AutenticacionGrpcClientPruebasUnitarias
{
    private readonly Mock<AutenticacionGrpc.AutenticacionGrpcClient> _mockClienteGrpc;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly AutenticacionGrpcClient _cliente;

    public AutenticacionGrpcClientPruebasUnitarias()
    {
        _mockClienteGrpc = new Mock<AutenticacionGrpc.AutenticacionGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        _cliente = new AutenticacionGrpcClient(_mockClienteGrpc.Object, _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AutenticacionGrpcClient(null!, _mockLogger.Object));
        Assert.Equal("grpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AutenticacionGrpcClient(_mockClienteGrpc.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var cliente = new AutenticacionGrpcClient(_mockClienteGrpc.Object, _mockLogger.Object);
        Assert.NotNull(cliente);
    }

    #endregion

    #region ValidarAccesoAsync

    [Fact]
    public async Task ValidarAccesoAsync_Exitoso_DeberiaRetornarResultadoConPermitidoTrue()
    {
        const string token = "token-jwt";
        const string rutaApi = "/api/test";
        const string metodoHttp = "GET";
        var idUsuario = Guid.NewGuid();
        var respuestaGrpc = new ValidarAccesoRespuesta
        {
            Permitido = true,
            Mensaje = "OK",
            CodigoError = "",
            IdUsuario = idUsuario.ToString()
        };

        _mockClienteGrpc
            .Setup(c => c.ValidarAccesoAsync(
                It.IsAny<ValidarAccesoSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ValidarAccesoRespuesta>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ValidarAccesoAsync(token, rutaApi, metodoHttp);

        Assert.NotNull(resultado);
        Assert.True(resultado.Permitido);
        Assert.Equal("OK", resultado.Mensaje);
        Assert.Equal(idUsuario, resultado.IdUsuario);
    }

    [Fact]
    public async Task ValidarAccesoAsync_ConRpcException_DeberiaRetornarPermitidoFalseYLoggear()
    {
        const string rutaApi = "/api/test";
        var rpcException = new RpcException(new Status(StatusCode.Unauthenticated, "Token inválido"));

        _mockClienteGrpc
            .Setup(c => c.ValidarAccesoAsync(
                It.IsAny<ValidarAccesoSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ValidarAccesoRespuesta>(
                Task.FromException<ValidarAccesoRespuesta>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ValidarAccesoAsync("token", rutaApi, "GET");

        Assert.NotNull(resultado);
        Assert.False(resultado.Permitido);
        Assert.Equal("Error al validar acceso", resultado.Mensaje);
        Assert.Equal("ERROR_VALIDACION", resultado.CodigoError);
        Assert.Null(resultado.IdUsuario);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains(rutaApi)),
                It.Is<Exception>(e => e == rpcException)),
            Times.Once);
    }

    [Fact]
    public async Task ValidarAccesoAsync_ConExcepcionGenerica_DeberiaRetornarPermitidoFalseYLoggear()
    {
        const string rutaApi = "/api/test";
        var excepcion = new InvalidOperationException("Error inesperado");

        _mockClienteGrpc
            .Setup(c => c.ValidarAccesoAsync(
                It.IsAny<ValidarAccesoSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ValidarAccesoRespuesta>(
                Task.FromException<ValidarAccesoRespuesta>(excepcion),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ValidarAccesoAsync("token", rutaApi, "POST");

        Assert.NotNull(resultado);
        Assert.False(resultado.Permitido);
        Assert.Equal("Error inesperado al validar acceso", resultado.Mensaje);
        Assert.Equal("ERROR_INESPERADO", resultado.CodigoError);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("inesperado") && s.Contains(rutaApi)),
                It.Is<Exception>(e => e == excepcion)),
            Times.Once);
    }

    #endregion
}
