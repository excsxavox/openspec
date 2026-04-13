using System.Collections.Generic;
using System.Reflection;
using Grpc.Core;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Api.Grpc;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;

namespace SaludSa.ConexionExterna.Api.PruebasUnitarias.Grpc;

/// <summary>
/// Pruebas unitarias para <see cref="MotorReglasServicioGrpc"/>.
/// Los mensajes protobuf se crean por reflexión sobre el ensamblado de la Api para evitar CS0433 (duplicado con Compartido).
/// </summary>
public class MotorReglasServicioGrpcPruebasUnitarias
{
    private const string NombreTipoRequest = "SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoRequest";

    private readonly Mock<ICalcularIncentivoPorReglaCasoDeUso> _mockCasoDeUso;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly MotorReglasServicioGrpc _servicioGrpc;

    public MotorReglasServicioGrpcPruebasUnitarias()
    {
        _mockCasoDeUso = new Mock<ICalcularIncentivoPorReglaCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();
        _servicioGrpc = new MotorReglasServicioGrpc(_mockCasoDeUso.Object, _mockLogger.Object);
    }

    private static ServerCallContext CrearServerCallContext()
    {
        return new ServerCallContextPruebas(CancellationToken.None);
    }

    private static object CrearCalcularReglaIncentivoRequest(
        string bodyJson,
        string? xStageCode = null,
        string? xPlan = null)
    {
        var tipoRequest = typeof(MotorReglasServicioGrpc).Assembly.GetType(NombreTipoRequest);
        Assert.NotNull(tipoRequest);
        var request = Activator.CreateInstance(tipoRequest);
        Assert.NotNull(request);
        tipoRequest.GetProperty("BodyJson")?.SetValue(request, bodyJson);
        if (xStageCode is not null)
        {
            tipoRequest.GetProperty("XStageCode")?.SetValue(request, xStageCode);
        }

        if (xPlan is not null)
        {
            tipoRequest.GetProperty("XPlan")?.SetValue(request, xPlan);
        }

        return request;
    }

    private static async Task<object> InvocarCalcularReglaIncentivoAsync(
        MotorReglasServicioGrpc servicio,
        object request,
        ServerCallContext context)
    {
        var metodo = typeof(MotorReglasServicioGrpc).GetMethod(
            nameof(MotorReglasServicioGrpc.CalcularReglaIncentivo),
            BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(metodo);
        var taskObj = metodo.Invoke(servicio, new[] { request, context });
        Assert.NotNull(taskObj);
        await ((Task)taskObj).ConfigureAwait(false);
        var propiedadResultado = taskObj.GetType().GetProperty("Result");
        Assert.NotNull(propiedadResultado);
        return propiedadResultado.GetValue(taskObj)!;
    }

    private static bool ObtenerExito(object response) =>
        (bool)response.GetType().GetProperty("Exito")!.GetValue(response)!;

    private static string ObtenerMensaje(object response) =>
        (string)response.GetType().GetProperty("Mensaje")!.GetValue(response)!;

    private static string ObtenerResultadoJson(object response) =>
        (string)response.GetType().GetProperty("ResultadoJson")!.GetValue(response)!;

    /// <summary>
    /// Contexto mínimo de gRPC para pruebas unitarias.
    /// </summary>
    private sealed class ServerCallContextPruebas : ServerCallContext
    {
        private readonly CancellationToken _cancellationToken;
        private readonly Metadata _responseTrailers = new();
        private Status _status;
        private WriteOptions? _writeOptions;

        public ServerCallContextPruebas(CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;
        }

        protected override string MethodCore => "test_method";
        protected override string HostCore => "localhost";
        protected override string PeerCore => "peer";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore => new();
        protected override CancellationToken CancellationTokenCore => _cancellationToken;
        protected override Metadata ResponseTrailersCore => _responseTrailers;
        protected override Status StatusCore
        {
            get => _status;
            set => _status = value;
        }

        protected override WriteOptions? WriteOptionsCore
        {
            get => _writeOptions;
            set => _writeOptions = value;
        }

        protected override AuthContext AuthContextCore => new("test", new Dictionary<string, List<AuthProperty>>());

        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options)
        {
            throw new NotSupportedException();
        }

        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders)
        {
            return Task.CompletedTask;
        }
    }

    [Fact]
    public void Constructor_ConCasoDeUsoNull_LanzaArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MotorReglasServicioGrpc(null!, _mockLogger.Object));

        Assert.Equal("calcularIncentivoPorReglaCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_LanzaArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MotorReglasServicioGrpc(_mockCasoDeUso.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CalcularReglaIncentivo_BodyJsonVacioORellenoBlanco_RetornaRespuestaConExitoFalse(string bodyJson)
    {
        var request = CrearCalcularReglaIncentivoRequest(bodyJson);

        var response = await InvocarCalcularReglaIncentivoAsync(_servicioGrpc, request, CrearServerCallContext());

        Assert.False(ObtenerExito(response));
        Assert.Contains("body_json", ObtenerMensaje(response), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("{}", ObtenerResultadoJson(response));
        _mockCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<CalcularIncentivoReglaRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CalcularReglaIncentivo_SolicitudValida_MapeaCamposYRetornaResultadoJson()
    {
        const string body = """{"regla":1}""";
        const string resultado = """{"incentivo":10}""";
        _mockCasoDeUso
            .Setup(x => x.EjecutarAsync(
                It.Is<CalcularIncentivoReglaRequest>(r =>
                    r.DataJson == body &&
                    r.XStageCode == "stg" &&
                    r.XPlan == "plan-x"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CalcularIncentivoReglaRespuesta { ResultadoJson = resultado });

        var request = CrearCalcularReglaIncentivoRequest(body, "stg", "plan-x");

        var response = await InvocarCalcularReglaIncentivoAsync(_servicioGrpc, request, CrearServerCallContext());

        Assert.True(ObtenerExito(response));
        Assert.Equal("OK", ObtenerMensaje(response));
        Assert.Equal(resultado, ObtenerResultadoJson(response));
        _mockCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<CalcularIncentivoReglaRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CalcularReglaIncentivo_ResultadoJsonNuloDelCasoDeUso_RetornaLlavesVacias()
    {
        _mockCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<CalcularIncentivoReglaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CalcularIncentivoReglaRespuesta { ResultadoJson = null! });

        var request = CrearCalcularReglaIncentivoRequest("{}");

        var response = await InvocarCalcularReglaIncentivoAsync(_servicioGrpc, request, CrearServerCallContext());

        Assert.True(ObtenerExito(response));
        Assert.Equal("{}", ObtenerResultadoJson(response));
    }

    [Fact]
    public async Task CalcularReglaIncentivo_CasoDeUsoLanzaExcepcion_RegistraErrorYRetornaRespuestaFallida()
    {
        _mockCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<CalcularIncentivoReglaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo motor"));

        var request = CrearCalcularReglaIncentivoRequest("{\"x\":1}");

        var response = await InvocarCalcularReglaIncentivoAsync(_servicioGrpc, request, CrearServerCallContext());

        Assert.False(ObtenerExito(response));
        Assert.Equal("{}", ObtenerResultadoJson(response));
        Assert.Contains("Error al calcular", ObtenerMensaje(response), StringComparison.OrdinalIgnoreCase);
        _mockLogger.Verify(
            x => x.Error(
                It.Is<string>(m => m.Contains("MotorReglas", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
