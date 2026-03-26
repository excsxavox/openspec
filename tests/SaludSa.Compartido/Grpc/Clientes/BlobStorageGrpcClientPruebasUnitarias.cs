using Grpc.Core;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.BlobStorage;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="BlobStorageGrpcClient"/>.
/// </summary>
public class BlobStorageGrpcClientPruebasUnitarias
{
    private readonly Mock<BlobStorageGrpc.BlobStorageGrpcClient> _mockCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly BlobStorageGrpcClient _cliente;

    public BlobStorageGrpcClientPruebasUnitarias()
    {
        _mockCliente = new Mock<BlobStorageGrpc.BlobStorageGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        _cliente = new BlobStorageGrpcClient(_mockCliente.Object, _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BlobStorageGrpcClient(null!, _mockLogger.Object));
        Assert.Equal("cliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BlobStorageGrpcClient(_mockCliente.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region CrearBlobAsync

    [Fact]
    public async Task CrearBlobAsync_ConRespuestaExitosa_DeberiaRetornarUri()
    {
        const string contenedor = "docs";
        const string nombreBlob = "test.pdf";
        var contenido = new byte[] { 1, 2, 3 };
        const string uriEsperada = "https://storage.blob/test.pdf";

        var respuesta = new BlobRespuesta
        {
            Exito = true,
            Mensaje = "OK",
            Blob = new BlobInfo { Uri = uriEsperada }
        };

        _mockCliente
            .Setup(c => c.CrearBlobAsync(
                It.IsAny<CrearBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<BlobRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.CrearBlobAsync(contenedor, nombreBlob, contenido);

        Assert.Equal(uriEsperada, resultado);
    }

    [Fact]
    public async Task CrearBlobAsync_ConRespuestaNoExitosa_DeberiaLanzarInvalidOperationException()
    {
        var respuesta = new BlobRespuesta { Exito = false, Mensaje = "Error de almacenamiento" };

        _mockCliente
            .Setup(c => c.CrearBlobAsync(
                It.IsAny<CrearBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<BlobRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _cliente.CrearBlobAsync("c", "n", Array.Empty<byte>()));

        Assert.Contains("Error al crear blob", ex.Message);
    }

    [Fact]
    public async Task CrearBlobAsync_ConRpcException_DeberiaLoggearYPropagar()
    {
        var rpcEx = new RpcException(new Status(StatusCode.Internal, "Error interno"));

        _mockCliente
            .Setup(c => c.CrearBlobAsync(
                It.IsAny<CrearBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<BlobRespuesta>(
                Task.FromException<BlobRespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.CrearBlobAsync("c", "n", Array.Empty<byte>()));

        Assert.Same(rpcEx, ex.InnerException);
        var inner = Assert.IsType<RpcException>(ex.InnerException);
        Assert.Equal(StatusCode.Internal, inner.StatusCode);
        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al crear blob",
                It.Is<Exception>(e => e == rpcEx),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("Contenedor") && d.ContainsKey("NombreBlob") && d.ContainsKey("Status"))),
            Times.Once);
    }

    #endregion

    #region EliminarBlobAsync

    [Fact]
    public async Task EliminarBlobAsync_ConRespuestaExitosa_DeberiaRetornarTrue()
    {
        var respuesta = new EliminarBlobRespuesta { Exito = true };

        _mockCliente
            .Setup(c => c.EliminarBlobAsync(
                It.IsAny<EliminarBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<EliminarBlobRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.EliminarBlobAsync("c", "n");

        Assert.True(resultado);
    }

    [Fact]
    public async Task EliminarBlobAsync_ConRespuestaNoExitosa_DeberiaRetornarFalse()
    {
        var respuesta = new EliminarBlobRespuesta { Exito = false };

        _mockCliente
            .Setup(c => c.EliminarBlobAsync(
                It.IsAny<EliminarBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<EliminarBlobRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.EliminarBlobAsync("c", "n");

        Assert.False(resultado);
    }

    [Fact]
    public async Task EliminarBlobAsync_ConStatusCodeNotFound_DeberiaRetornarFalse()
    {
        var rpcEx = new RpcException(new Status(StatusCode.NotFound, "No encontrado"));

        _mockCliente
            .Setup(c => c.EliminarBlobAsync(
                It.IsAny<EliminarBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<EliminarBlobRespuesta>(
                Task.FromException<EliminarBlobRespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.EliminarBlobAsync("c", "n");

        Assert.False(resultado);
    }

    [Fact]
    public async Task EliminarBlobAsync_ConRpcExceptionDistintaANotFound_DeberiaLoggearYPropagar()
    {
        var rpcEx = new RpcException(new Status(StatusCode.PermissionDenied, "Denegado"));

        _mockCliente
            .Setup(c => c.EliminarBlobAsync(
                It.IsAny<EliminarBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<EliminarBlobRespuesta>(
                Task.FromException<EliminarBlobRespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.EliminarBlobAsync("c", "n"));

        Assert.Same(rpcEx, ex.InnerException);
        var inner = Assert.IsType<RpcException>(ex.InnerException);
        Assert.Equal(StatusCode.PermissionDenied, inner.StatusCode);
    }

    #endregion

    #region ObtenerBlobAsync

    [Fact]
    public async Task ObtenerBlobAsync_ConRespuestaExitosa_DeberiaRetornarContenido()
    {
        var contenidoEsperado = new byte[] { 10, 20, 30 };
        var respuesta = new ObtenerBlobRespuesta
        {
            Exito = true,
            Contenido = Google.Protobuf.ByteString.CopyFrom(contenidoEsperado)
        };

        _mockCliente
            .Setup(c => c.ObtenerBlobAsync(
                It.IsAny<ObtenerBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerBlobRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerBlobAsync("c", "n");

        Assert.NotNull(resultado);
        Assert.True(contenidoEsperado.SequenceEqual(resultado!));
    }

    [Fact]
    public async Task ObtenerBlobAsync_ConRespuestaNoExitosa_DeberiaRetornarNull()
    {
        var respuesta = new ObtenerBlobRespuesta { Exito = false };

        _mockCliente
            .Setup(c => c.ObtenerBlobAsync(
                It.IsAny<ObtenerBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerBlobRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerBlobAsync("c", "n");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerBlobAsync_ConStatusCodeNotFound_DeberiaRetornarNull()
    {
        var rpcEx = new RpcException(new Status(StatusCode.NotFound, "No encontrado"));

        _mockCliente
            .Setup(c => c.ObtenerBlobAsync(
                It.IsAny<ObtenerBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerBlobRespuesta>(
                Task.FromException<ObtenerBlobRespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerBlobAsync("c", "n");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerBlobAsync_ConRpcExceptionDistintaANotFound_DeberiaLoggearYPropagar()
    {
        var rpcEx = new RpcException(new Status(StatusCode.Internal, "Error"));

        _mockCliente
            .Setup(c => c.ObtenerBlobAsync(
                It.IsAny<ObtenerBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerBlobRespuesta>(
                Task.FromException<ObtenerBlobRespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.ObtenerBlobAsync("c", "n"));

        Assert.Same(rpcEx, ex.InnerException);
        var inner = Assert.IsType<RpcException>(ex.InnerException);
        Assert.Equal(StatusCode.Internal, inner.StatusCode);
    }

    #endregion
}
