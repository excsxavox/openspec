using Grpc.Core;
using Moq;
using SaludSa.Autenticacion.Api.Grpc;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using Xunit;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Cliente gRPC de prueba que devuelve respuestas configuradas sin llamar al servidor.
/// </summary>
internal sealed class AutenticacionGrpcClientStub : AutenticacionGrpc.AutenticacionGrpcClient
{
    private readonly Func<ValidarAccesoSolicitud, AsyncUnaryCall<ValidarAccesoRespuesta>> _responder;

    public AutenticacionGrpcClientStub(CallInvoker invoker, Func<ValidarAccesoSolicitud, AsyncUnaryCall<ValidarAccesoRespuesta>> responder)
        : base(invoker)
    {
        _responder = responder;
    }

    public override AsyncUnaryCall<ValidarAccesoRespuesta> ValidarAccesoAsync(ValidarAccesoSolicitud request, Metadata headers, DateTime? deadline, CancellationToken cancellationToken)
    {
        return _responder(request);
    }
}

/// <summary>
/// Pruebas unitarias para <see cref="AutenticacionGrpcClient"/>.
/// </summary>
public class AutenticacionGrpcClientPruebasUnitarias
{
    private static AsyncUnaryCall<ValidarAccesoRespuesta> CrearRespuestaExitosa(bool permitido, string mensaje, string codigoError, string? idUsuario)
    {
        var respuesta = new ValidarAccesoRespuesta
        {
            Permitido = permitido,
            Mensaje = mensaje,
            CodigoError = codigoError ?? string.Empty,
            IdUsuario = idUsuario ?? string.Empty
        };
        return new AsyncUnaryCall<ValidarAccesoRespuesta>(
            Task.FromResult(respuesta),
            Task.FromResult(new Metadata()),
            () => Status.DefaultSuccess,
            () => new Metadata(),
            () => { });
    }

    private static AsyncUnaryCall<ValidarAccesoRespuesta> CrearRespuestaConExcepcion(Exception ex)
    {
        var task = Task.FromException<ValidarAccesoRespuesta>(ex);
        return new AsyncUnaryCall<ValidarAccesoRespuesta>(
            task,
            Task.FromResult(new Metadata()),
            () => Status.DefaultSuccess,
            () => new Metadata(),
            () => { });
    }

    private static AutenticacionGrpc.AutenticacionGrpcClient CrearStub(Func<ValidarAccesoSolicitud, AsyncUnaryCall<ValidarAccesoRespuesta>> responder)
    {
        var channel = new global::Grpc.Core.Channel("127.0.0.1", 1, ChannelCredentials.Insecure);
        var invoker = channel.CreateCallInvoker();
        return new AutenticacionGrpcClientStub(invoker, responder);
    }

    [Fact]
    public void Constructor_GrpcClientNull_LanzaArgumentNullException()
    {
        var logger = new Mock<ILoggerPort>().Object;
        Assert.Throws<ArgumentNullException>(() =>
            new AutenticacionGrpcClient(null!, logger));
    }

    [Fact]
    public void Constructor_LoggerNull_LanzaArgumentNullException()
    {
        var grpcClient = CrearStub(_ => CrearRespuestaExitosa(false, "", "", null));
        Assert.Throws<ArgumentNullException>(() =>
            new AutenticacionGrpcClient(grpcClient, null!));
    }

    [Fact]
    public async Task ValidarAccesoAsync_RespuestaPermitido_DevuelveResultadoConIdUsuario()
    {
        var idUsuario = Guid.NewGuid().ToString();
        var grpcClient = CrearStub(_ => CrearRespuestaExitosa(true, "OK", "", idUsuario));
        var sut = new AutenticacionGrpcClient(grpcClient, new Mock<ILoggerPort>().Object);

        var resultado = await sut.ValidarAccesoAsync("token", "/api/test", "GET");

        Assert.True(resultado.Permitido);
        Assert.Equal("OK", resultado.Mensaje);
        Assert.Equal(Guid.Parse(idUsuario), resultado.IdUsuario);
    }

    [Fact]
    public async Task ValidarAccesoAsync_MetodoHttpNull_UsaGetPorDefecto()
    {
        ValidarAccesoSolicitud? solicitudCapturada = null;
        var grpcClient = CrearStub(s =>
        {
            solicitudCapturada = s;
            return CrearRespuestaExitosa(true, "OK", "", null);
        });
        var sut = new AutenticacionGrpcClient(grpcClient, new Mock<ILoggerPort>().Object);

        await sut.ValidarAccesoAsync("t", "/ruta", null!);

        Assert.NotNull(solicitudCapturada);
        Assert.Equal("GET", solicitudCapturada.MetodoHttp);
    }

    [Fact]
    public async Task ValidarAccesoAsync_RpcException_DevuelveNoPermitidoYRegistraError()
    {
        var grpcClient = CrearStub(_ => CrearRespuestaConExcepcion(new RpcException(Status.DefaultCancelled)));
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new AutenticacionGrpcClient(grpcClient, mockLogger.Object);

        var resultado = await sut.ValidarAccesoAsync("token", "/api/ruta", "POST");

        Assert.False(resultado.Permitido);
        Assert.Equal("Error al validar acceso", resultado.Mensaje);
        Assert.Equal("ERROR_VALIDACION", resultado.CodigoError);
        Assert.Null(resultado.IdUsuario);
        mockLogger.Verify(x => x.Error(It.Is<string>(s => s.Contains("gRPC") && s.Contains("/api/ruta")), It.IsAny<RpcException>()), Times.Once);
    }

    [Fact]
    public async Task ValidarAccesoAsync_ExcepcionGenerica_DevuelveNoPermitidoYCodigoErrorInesperado()
    {
        var grpcClient = CrearStub(_ => CrearRespuestaConExcepcion(new InvalidOperationException("fallo")));
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new AutenticacionGrpcClient(grpcClient, mockLogger.Object);

        var resultado = await sut.ValidarAccesoAsync("token", "/api/ruta", "GET");

        Assert.False(resultado.Permitido);
        Assert.Equal("Error inesperado al validar acceso", resultado.Mensaje);
        Assert.Equal("ERROR_INESPERADO", resultado.CodigoError);
        mockLogger.Verify(x => x.Error(It.Is<string>(s => s.Contains("inesperado")), It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public async Task ValidarAccesoAsync_IdUsuarioNoGuid_DevuelveNullEnResultado()
    {
        var grpcClient = CrearStub(_ => CrearRespuestaExitosa(true, "OK", "", "no-es-guid"));
        var sut = new AutenticacionGrpcClient(grpcClient, new Mock<ILoggerPort>().Object);

        var resultado = await sut.ValidarAccesoAsync("token", "/api/test", "GET");

        Assert.True(resultado.Permitido);
        Assert.Null(resultado.IdUsuario);
    }
}
