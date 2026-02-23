using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.BlobStorage;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="BlobStorageGrpcClient"/>.
/// </summary>
public class BlobStorageGrpcClientPruebasUnitarias
{
    private readonly Mock<BlobStorageGrpc.BlobStorageGrpcClient> _mockClienteGrpc;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly BlobStorageGrpcClient _cliente;

    public BlobStorageGrpcClientPruebasUnitarias()
    {
        _mockClienteGrpc = new Mock<BlobStorageGrpc.BlobStorageGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        _cliente = new BlobStorageGrpcClient(_mockClienteGrpc.Object, _mockLogger.Object);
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
            new BlobStorageGrpcClient(_mockClienteGrpc.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region CrearBlobAsync

    [Fact]
    public async Task CrearBlobAsync_Exitoso_DeberiaRetornarUri()
    {
        const string contenedor = "contenedor";
        const string nombreBlob = "archivo.txt";
        var contenido = new byte[] { 1, 2, 3 };
        const string uriEsperada = "https://storage/cont/archivo.txt";
        var respuestaGrpc = new BlobRespuesta
        {
            Exito = true,
            Blob = new BlobInfo { Uri = uriEsperada }
        };

        _mockClienteGrpc
            .Setup(c => c.CrearBlobAsync(
                It.IsAny<CrearBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<BlobRespuesta>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.CrearBlobAsync(contenedor, nombreBlob, contenido);

        Assert.Equal(uriEsperada, resultado);
    }

    [Fact]
    public async Task CrearBlobAsync_ConRpcException_DeberiaLoggearYPropagarExcepcion()
    {
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error"));
        _mockClienteGrpc
            .Setup(c => c.CrearBlobAsync(
                It.IsAny<CrearBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<BlobRespuesta>(
                Task.FromException<BlobRespuesta>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _cliente.CrearBlobAsync("cont", "blob", Array.Empty<byte>()));

        Assert.Same(rpcException, ex);
        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al crear blob",
                It.Is<Exception>(e => e == rpcException),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("Contenedor") && d.ContainsKey("NombreBlob") && d.ContainsKey("Status"))),
            Times.Once);
    }

    #endregion

    #region EliminarBlobAsync

    [Fact]
    public async Task EliminarBlobAsync_Exitoso_DeberiaRetornarTrue()
    {
        var respuestaGrpc = new EliminarBlobRespuesta { Exito = true };
        _mockClienteGrpc
            .Setup(c => c.EliminarBlobAsync(
                It.IsAny<EliminarBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<EliminarBlobRespuesta>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.EliminarBlobAsync("cont", "blob");

        Assert.True(resultado);
    }

    [Fact]
    public async Task EliminarBlobAsync_ConNotFound_DeberiaRetornarFalse()
    {
        var rpcException = new RpcException(new Status(StatusCode.NotFound, "No encontrado"));
        _mockClienteGrpc
            .Setup(c => c.EliminarBlobAsync(
                It.IsAny<EliminarBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<EliminarBlobRespuesta>(
                Task.FromException<EliminarBlobRespuesta>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.EliminarBlobAsync("cont", "blob");

        Assert.False(resultado);
    }

    #endregion

    #region ObtenerBlobAsync

    [Fact]
    public async Task ObtenerBlobAsync_Exitoso_DeberiaRetornarBytes()
    {
        var bytesEsperados = new byte[] { 10, 20, 30 };
        var respuestaGrpc = new ObtenerBlobRespuesta
        {
            Exito = true,
            Contenido = Google.Protobuf.ByteString.CopyFrom(bytesEsperados)
        };
        _mockClienteGrpc
            .Setup(c => c.ObtenerBlobAsync(
                It.IsAny<ObtenerBlobSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerBlobRespuesta>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerBlobAsync("cont", "blob");

        Assert.NotNull(resultado);
        Assert.Equal(bytesEsperados, resultado);
    }

    #endregion
}
