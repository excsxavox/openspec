using Grpc.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Grpc.Documentos;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="DocumentosGrpcClient"/>.
/// </summary>
public class DocumentosGrpcClientPruebasUnitarias
{
    private readonly Mock<DocumentosGrpc.DocumentosGrpcClient> _mockCliente;
    private readonly Mock<ILogger<DocumentosGrpcClient>> _mockLogger;
    private readonly DocumentosGrpcClient _cliente;

    public DocumentosGrpcClientPruebasUnitarias()
    {
        _mockCliente = new Mock<DocumentosGrpc.DocumentosGrpcClient>();
        _mockLogger = new Mock<ILogger<DocumentosGrpcClient>>();
        _mockLogger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _cliente = new DocumentosGrpcClient(_mockCliente.Object, _mockLogger.Object);
    }

    #region ConvertirHtmlAPdfAsync

    [Fact]
    public async Task ConvertirHtmlAPdfAsync_ConRespuestaExitosa_DeberiaRetornarBytesPdf()
    {
        var htmlPlantillas = new List<string> { "<html><body>Test</body></html>" };
        var pdfBytesEsperados = new byte[] { 0x25, 0x50, 0x44, 0x46 }; // PDF header
        var respuesta = new ConvertirHtmlAPdfRespuesta
        {
            Exito = true,
            Mensaje = "OK",
            PdfBytes = Google.Protobuf.ByteString.CopyFrom(pdfBytesEsperados)
        };

        _mockCliente
            .Setup(c => c.ConvertirHtmlAPdfAsync(
                It.IsAny<ConvertirHtmlAPdfSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ConvertirHtmlAPdfRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ConvertirHtmlAPdfAsync(htmlPlantillas);

        Assert.NotNull(resultado);
        Assert.True(pdfBytesEsperados.SequenceEqual(resultado));
    }

    [Fact]
    public async Task ConvertirHtmlAPdfAsync_ConRespuestaNoExitosa_DeberiaLanzarInvalidOperationException()
    {
        var htmlPlantillas = new List<string> { "<html></html>" };
        var respuesta = new ConvertirHtmlAPdfRespuesta
        {
            Exito = false,
            Mensaje = "Error de conversión"
        };

        _mockCliente
            .Setup(c => c.ConvertirHtmlAPdfAsync(
                It.IsAny<ConvertirHtmlAPdfSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ConvertirHtmlAPdfRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _cliente.ConvertirHtmlAPdfAsync(htmlPlantillas));

        Assert.Contains("Error al convertir HTML a PDF", ex.Message);
        Assert.Contains("Error de conversión", ex.Message);
    }

    [Fact]
    public async Task ConvertirHtmlAPdfAsync_ConRpcException_DeberiaLanzarInvalidOperationExceptionConInnerException()
    {
        var htmlPlantillas = new List<string> { "<html></html>" };
        var rpcEx = new RpcException(new Status(StatusCode.Internal, "Error gRPC"));

        _mockCliente
            .Setup(c => c.ConvertirHtmlAPdfAsync(
                It.IsAny<ConvertirHtmlAPdfSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ConvertirHtmlAPdfRespuesta>(
                Task.FromException<ConvertirHtmlAPdfRespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _cliente.ConvertirHtmlAPdfAsync(htmlPlantillas));

        Assert.Contains("Error gRPC al convertir HTML a PDF", ex.Message);
        Assert.Equal(rpcEx, ex.InnerException);
    }

    [Fact]
    public async Task ConvertirHtmlAPdfAsync_ConOpcionesPersonalizadas_DeberiaIncluirOpcionesEnSolicitud()
    {
        var htmlPlantillas = new List<string> { "<html></html>" };
        var opciones = new SaludSa.Compartido.Grpc.Contratos.OpcionesPdf
        {
            Orientacion = "Landscape",
            TamanoPapel = "A4",
            MargenSuperior = 10,
            MargenInferior = 10,
            MargenIzquierdo = 15,
            MargenDerecho = 15,
            IncluirHeader = true,
            IncluirFooter = true
        };
        var respuesta = new ConvertirHtmlAPdfRespuesta
        {
            Exito = true,
            PdfBytes = Google.Protobuf.ByteString.CopyFrom(new byte[] { 1, 2, 3 })
        };

        ConvertirHtmlAPdfSolicitud? solicitudCapturada = null;
        _mockCliente
            .Setup(c => c.ConvertirHtmlAPdfAsync(
                It.IsAny<ConvertirHtmlAPdfSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConvertirHtmlAPdfSolicitud, Metadata, DateTime?, CancellationToken>(
                (s, _, _, _) => solicitudCapturada = s)
            .Returns(new AsyncUnaryCall<ConvertirHtmlAPdfRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        await _cliente.ConvertirHtmlAPdfAsync(htmlPlantillas, opcionesPersonalizadas: opciones);

        Assert.NotNull(solicitudCapturada?.Opciones);
        Assert.Equal("Landscape", solicitudCapturada.Opciones.Orientacion);
        Assert.True(solicitudCapturada.Opciones.IncluirHeader);
    }

    #endregion
}
