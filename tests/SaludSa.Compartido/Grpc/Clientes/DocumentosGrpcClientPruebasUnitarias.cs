using Grpc.Core;
using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Documentos;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="DocumentosGrpcClient"/>.
/// </summary>
public class DocumentosGrpcClientPruebasUnitarias
{
    private readonly Mock<DocumentosGrpc.DocumentosGrpcClient> _mockClienteGrpc;
    private readonly Mock<ILogger<DocumentosGrpcClient>> _mockLogger;
    private readonly DocumentosGrpcClient _cliente;

    public DocumentosGrpcClientPruebasUnitarias()
    {
        _mockClienteGrpc = new Mock<DocumentosGrpc.DocumentosGrpcClient>();
        _mockLogger = new Mock<ILogger<DocumentosGrpcClient>>();
        _mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _cliente = new DocumentosGrpcClient(_mockClienteGrpc.Object, _mockLogger.Object);
    }

    #region ConvertirHtmlAPdfAsync

    [Fact]
    public async Task ConvertirHtmlAPdfAsync_Exitoso_DeberiaRetornarBytesPdf()
    {
        var htmlPlantillas = new List<string> { "<html><body>Test</body></html>" };
        var bytesPdf = new byte[] { 0x25, 0x50, 0x44, 0x46 }; // PDF header
        var respuestaGrpc = new ConvertirHtmlAPdfRespuesta
        {
            Exito = true,
            PdfBytes = Google.Protobuf.ByteString.CopyFrom(bytesPdf)
        };

        _mockClienteGrpc
            .Setup(c => c.ConvertirHtmlAPdfAsync(
                It.IsAny<ConvertirHtmlAPdfSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ConvertirHtmlAPdfRespuesta>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ConvertirHtmlAPdfAsync(htmlPlantillas);

        Assert.NotNull(resultado);
        Assert.Equal(bytesPdf, resultado);
    }

    [Fact]
    public async Task ConvertirHtmlAPdfAsync_ConRpcException_DeberiaEnvolverEnInvalidOperationException()
    {
        var htmlPlantillas = new List<string> { "<html></html>" };
        var rpcException = new RpcException(new Status(StatusCode.Internal, "Error servidor"));

        _mockClienteGrpc
            .Setup(c => c.ConvertirHtmlAPdfAsync(
                It.IsAny<ConvertirHtmlAPdfSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ConvertirHtmlAPdfRespuesta>(
                Task.FromException<ConvertirHtmlAPdfRespuesta>(rpcException),
                Task.FromResult(new Metadata()),
                () => rpcException.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _cliente.ConvertirHtmlAPdfAsync(htmlPlantillas));

        Assert.Contains("gRPC", ex.Message);
        Assert.Same(rpcException, ex.InnerException);
    }

    #endregion
}
