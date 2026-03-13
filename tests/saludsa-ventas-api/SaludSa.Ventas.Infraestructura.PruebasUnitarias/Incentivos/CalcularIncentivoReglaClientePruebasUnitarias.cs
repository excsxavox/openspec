using Grpc.Core;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.MotorReglas;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Infraestructura.Incentivos;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Incentivos;

/// <summary>
/// Pruebas unitarias para <see cref="CalcularIncentivoReglaCliente"/>.
/// </summary>
public class CalcularIncentivoReglaClientePruebasUnitarias
{
    private static IOptions<CalcularIncentivoReglaClienteOpciones> OpcionesValidas()
    {
        var opts = new CalcularIncentivoReglaClienteOpciones();
        return Options.Create(opts);
    }

    [Fact]
    public void Constructor_ConMotorReglasClientNull_DeberiaLanzarArgumentNullException()
    {
        var logger = Mock.Of<ILoggerPort>();
        Assert.Throws<ArgumentNullException>(() =>
            new CalcularIncentivoReglaCliente(null!, OpcionesValidas(), logger));
    }

    [Fact]
    public void Constructor_ConOpcionesNull_DeberiaLanzarArgumentNullException()
    {
        var client = new FakeMotorReglasGrpcClient(new CalcularReglaIncentivoResponse { Exito = true });
        var logger = Mock.Of<ILoggerPort>();
        Assert.Throws<ArgumentNullException>(() =>
            new CalcularIncentivoReglaCliente(client, null!, logger));
    }

    [Fact]
    public void Constructor_ConLoggerPortNull_DeberiaLanzarArgumentNullException()
    {
        var client = new FakeMotorReglasGrpcClient(new CalcularReglaIncentivoResponse { Exito = true });
        Assert.Throws<ArgumentNullException>(() =>
            new CalcularIncentivoReglaCliente(client, OpcionesValidas(), null!));
    }

    [Fact]
    public async Task CalcularAsync_ConSolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var client = new FakeMotorReglasGrpcClient(new CalcularReglaIncentivoResponse { Exito = true });
        var sut = new CalcularIncentivoReglaCliente(client, OpcionesValidas(), Mock.Of<ILoggerPort>());
        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.CalcularAsync(null!));
    }

    [Fact]
    public async Task CalcularAsync_CuandoMotorDevuelveExitoYResultadoJson_DeberiaDevolverResultadoMapeado()
    {
        var response = new CalcularReglaIncentivoResponse
        {
            Exito = true,
            ResultadoJson = "{\"incentivo\": 42, \"nivel\": \"Oro\"}"
        };
        var client = new FakeMotorReglasGrpcClient(response);
        var sut = new CalcularIncentivoReglaCliente(client, OpcionesValidas(), Mock.Of<ILoggerPort>());
        var solicitud = new CalcularReglaRequest
        {
            ParametrosRegla = new Dictionary<string, object?>(),
            Parametros = new List<ParametroItemDto>()
        };

        var resultado = await sut.CalcularAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Resultado);
        Assert.Equal(2, resultado.Resultado.Count);
        Assert.Equal(42m, resultado.Resultado["incentivo"]);
        Assert.Equal("Oro", resultado.Resultado["nivel"]);
    }

    [Fact]
    public async Task CalcularAsync_CuandoMotorDevuelveExitoSinResultadoJson_DeberiaDevolverDiccionarioVacio()
    {
        var response = new CalcularReglaIncentivoResponse { Exito = true, ResultadoJson = "" };
        var client = new FakeMotorReglasGrpcClient(response);
        var sut = new CalcularIncentivoReglaCliente(client, OpcionesValidas(), Mock.Of<ILoggerPort>());
        var solicitud = new CalcularReglaRequest { ParametrosRegla = new Dictionary<string, object?>(), Parametros = new List<ParametroItemDto>() };

        var resultado = await sut.CalcularAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Resultado);
        Assert.Empty(resultado.Resultado);
    }

    [Fact]
    public async Task CalcularAsync_CuandoMotorDevuelveExitoFalse_DeberiaLanzarErrorOperacionExceptionYLoggear()
    {
        var response = new CalcularReglaIncentivoResponse { Exito = false, Mensaje = "Regla no aplicable" };
        var client = new FakeMotorReglasGrpcClient(response);
        var logger = new Mock<ILoggerPort>();
        var sut = new CalcularIncentivoReglaCliente(client, OpcionesValidas(), logger.Object);
        var solicitud = new CalcularReglaRequest { ParametrosRegla = new Dictionary<string, object?>(), Parametros = new List<ParametroItemDto>() };

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() => sut.CalcularAsync(solicitud));

        Assert.NotNull(ex);
        logger.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("Motor de Reglas devolvió error")), It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task CalcularAsync_CuandoMotorLanzaRpcException_DeberiaLanzarErrorOperacionExceptionYLoggear()
    {
        var client = new FakeMotorReglasGrpcClientRpcException();
        var logger = new Mock<ILoggerPort>();
        var sut = new CalcularIncentivoReglaCliente(client, OpcionesValidas(), logger.Object);
        var solicitud = new CalcularReglaRequest { ParametrosRegla = new Dictionary<string, object?>(), Parametros = new List<ParametroItemDto>() };

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() => sut.CalcularAsync(solicitud));

        Assert.Contains("motor de reglas de incentivos", ex.Message);
        logger.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("Error gRPC")), It.IsAny<Exception>()),
            Times.Once);
    }

    /// <summary>
    /// Cliente fake que devuelve una respuesta configurada para <see cref="CalcularReglaIncentivoAsync"/>.
    /// </summary>
    private sealed class FakeMotorReglasGrpcClient : MotorReglasGrpc.MotorReglasGrpcClient
    {
        private readonly CalcularReglaIncentivoResponse _response;

        public FakeMotorReglasGrpcClient(CalcularReglaIncentivoResponse response)
        {
            _response = response;
        }

        public override AsyncUnaryCall<CalcularReglaIncentivoResponse> CalcularReglaIncentivoAsync(
            CalcularReglaIncentivoRequest request,
            Metadata? headers = null,
            DateTime? deadline = null,
            CancellationToken cancellationToken = default)
        {
            return new AsyncUnaryCall<CalcularReglaIncentivoResponse>(
                Task.FromResult(_response),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { });
        }
    }

    /// <summary>
    /// Cliente fake que lanza <see cref="RpcException"/> para simular fallo gRPC.
    /// </summary>
    private sealed class FakeMotorReglasGrpcClientRpcException : MotorReglasGrpc.MotorReglasGrpcClient
    {
        public override AsyncUnaryCall<CalcularReglaIncentivoResponse> CalcularReglaIncentivoAsync(
            CalcularReglaIncentivoRequest request,
            Metadata? headers = null,
            DateTime? deadline = null,
            CancellationToken cancellationToken = default)
        {
            var tcs = new TaskCompletionSource<CalcularReglaIncentivoResponse>();
            tcs.SetException(new RpcException(Status.DefaultCancelled, "Cancelado"));
            return new AsyncUnaryCall<CalcularReglaIncentivoResponse>(
                tcs.Task,
                Task.FromResult(new Metadata()),
                () => Status.DefaultCancelled,
                () => new Metadata(),
                () => { });
        }
    }
}
