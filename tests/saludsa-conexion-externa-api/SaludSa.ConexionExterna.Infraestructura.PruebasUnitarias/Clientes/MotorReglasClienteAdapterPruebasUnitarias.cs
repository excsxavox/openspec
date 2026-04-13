using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.Config;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;
using SaludSa.ConexionExterna.Infraestructura.Clientes;

namespace SaludSa.ConexionExterna.Infraestructura.PruebasUnitarias.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="MotorReglasClienteAdapter"/>.
/// </summary>
public class MotorReglasClienteAdapterPruebasUnitarias
{
    private readonly Mock<IHttpClientFactory> _mockFactory;
    private readonly Mock<ILoggerPort> _mockLogger;

    public MotorReglasClienteAdapterPruebasUnitarias()
    {
        _mockFactory = new Mock<IHttpClientFactory>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private MotorReglasClienteAdapter CrearSut(IOptions<MotorReglasClienteOptions> opciones)
    {
        return new MotorReglasClienteAdapter(_mockFactory.Object, opciones, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConHttpClientFactoryNull_LanzaArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MotorReglasClienteAdapter(
                null!,
                Options.Create(new MotorReglasClienteOptions()),
                _mockLogger.Object));

        Assert.Equal("httpClientFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesNull_LanzaArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MotorReglasClienteAdapter(
                _mockFactory.Object,
                null!,
                _mockLogger.Object));

        Assert.Equal("opciones", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_LanzaArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MotorReglasClienteAdapter(
                _mockFactory.Object,
                Options.Create(new MotorReglasClienteOptions()),
                null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CalcularAsync_BaseUrlVacia_RetornaJsonVacioLocal(string? baseUrl)
    {
        var opciones = new MotorReglasClienteOptions { BaseUrl = baseUrl ?? string.Empty };
        var sut = CrearSut(Options.Create(opciones));
        var request = new CalcularIncentivoReglaRequest { DataJson = "{\"x\":1}" };

        var resultado = await sut.CalcularAsync(request);

        Assert.Equal("{}", resultado.ResultadoJson);
        _mockFactory.Verify(f => f.CreateClient(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CalcularAsync_DataJsonVacioConBaseUrlConfigurada_LanzaInvalidOperationException(string? dataJson)
    {
        var opciones = new MotorReglasClienteOptions { BaseUrl = "https://motor.test" };
        var sut = CrearSut(Options.Create(opciones));
        var request = new CalcularIncentivoReglaRequest { DataJson = dataJson ?? string.Empty };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CalcularAsync(request));

        Assert.Contains("DataJson", ex.Message, StringComparison.Ordinal);
        _mockFactory.Verify(f => f.CreateClient("MotorReglas"), Times.Never);
    }

    [Fact]
    public async Task CalcularAsync_LlamadaExitosa_ConHeadersPorDefectoYExtraePropiedadDatos()
    {
        const string cuerpoRequest = """{"param":1}""";
        var opciones = new MotorReglasClienteOptions
        {
            BaseUrl = "https://motor.test/",
            Code = "Nexsa",
            PlanCodigo = "DUMMY",
            PlanVersion = 31,
            StageCode = "INC_VEN_ELEGIBLES"
        };
        var respuestaApi = """{"ok":true,"Datos":{"incentivo":99}}""";
        var handler = CrearHttpMessageHandler(new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(respuestaApi, Encoding.UTF8, "application/json")
        });
        var httpClient = new HttpClient(handler.Object);
        _mockFactory.Setup(f => f.CreateClient("MotorReglas")).Returns(httpClient);
        var sut = CrearSut(Options.Create(opciones));
        var request = new CalcularIncentivoReglaRequest { DataJson = cuerpoRequest };

        var resultado = await sut.CalcularAsync(request);

        Assert.Equal("""{"incentivo":99}""", resultado.ResultadoJson);
        handler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Method == HttpMethod.Post &&
                req.RequestUri != null &&
                req.RequestUri.ToString().StartsWith("https://motor.test/api/ExecuteStage?code=Nexsa", StringComparison.Ordinal)),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task CalcularAsync_CodeVacioEnOpciones_UsaNexsaEnQuery()
    {
        var opciones = new MotorReglasClienteOptions
        {
            BaseUrl = "https://motor.test",
            Code = ""
        };
        var handler = CrearHttpMessageHandler(new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        });
        _mockFactory.Setup(f => f.CreateClient("MotorReglas")).Returns(new HttpClient(handler.Object));
        var sut = CrearSut(Options.Create(opciones));

        await sut.CalcularAsync(new CalcularIncentivoReglaRequest { DataJson = "{}" });

        handler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.RequestUri != null &&
                req.RequestUri.Query.Contains("code=Nexsa", StringComparison.Ordinal)),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task CalcularAsync_UsaXPlanYXStageCodeDelRequestCuandoVienenInformados()
    {
        var opciones = new MotorReglasClienteOptions { BaseUrl = "https://motor.test" };
        HttpRequestMessage? capturada = null;
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync((HttpRequestMessage req, CancellationToken _) =>
            {
                capturada = req;
                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent("{}", Encoding.UTF8, "application/json")
                };
            });
        _mockFactory.Setup(f => f.CreateClient("MotorReglas")).Returns(new HttpClient(handler.Object));
        var sut = CrearSut(Options.Create(opciones));
        var request = new CalcularIncentivoReglaRequest
        {
            DataJson = "{}",
            XPlan = "plan-directo",
            XStageCode = "STG-01"
        };

        await sut.CalcularAsync(request);

        Assert.NotNull(capturada);
        Assert.True(capturada.Headers.TryGetValues("x-plan", out var planes));
        Assert.Contains("plan-directo", planes);
        Assert.True(capturada.Headers.TryGetValues("x-stageCode", out var stages));
        Assert.Contains("STG-01", stages);
    }

    [Fact]
    public async Task CalcularAsync_ConBearerToken_AgregaAuthorization()
    {
        var opciones = new MotorReglasClienteOptions
        {
            BaseUrl = "https://motor.test",
            BearerToken = "token-secreto"
        };
        HttpRequestMessage? capturada = null;
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync((HttpRequestMessage req, CancellationToken _) =>
            {
                capturada = req;
                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent("{}", Encoding.UTF8, "application/json")
                };
            });
        _mockFactory.Setup(f => f.CreateClient("MotorReglas")).Returns(new HttpClient(handler.Object));
        var sut = CrearSut(Options.Create(opciones));

        await sut.CalcularAsync(new CalcularIncentivoReglaRequest { DataJson = "{}" });

        Assert.NotNull(capturada);
        Assert.NotNull(capturada.Headers.Authorization);
        Assert.Equal("Bearer", capturada.Headers.Authorization.Scheme);
        Assert.Equal("token-secreto", capturada.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task CalcularAsync_SinBearerToken_NoEstableceAuthorization()
    {
        var opciones = new MotorReglasClienteOptions { BaseUrl = "https://motor.test", BearerToken = "" };
        HttpRequestMessage? capturada = null;
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync((HttpRequestMessage req, CancellationToken _) =>
            {
                capturada = req;
                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent("{}", Encoding.UTF8, "application/json")
                };
            });
        _mockFactory.Setup(f => f.CreateClient("MotorReglas")).Returns(new HttpClient(handler.Object));
        var sut = CrearSut(Options.Create(opciones));

        await sut.CalcularAsync(new CalcularIncentivoReglaRequest { DataJson = "{}" });

        Assert.NotNull(capturada);
        Assert.Null(capturada.Headers.Authorization);
    }

    [Fact]
    public async Task CalcularAsync_RespuestaSinPropiedadDatos_DevuelveJsonCompleto()
    {
        var opciones = new MotorReglasClienteOptions { BaseUrl = "https://motor.test" };
        const string json = """{"solo":"raiz"}""";
        var handler = CrearHttpMessageHandler(new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
        _mockFactory.Setup(f => f.CreateClient("MotorReglas")).Returns(new HttpClient(handler.Object));
        var sut = CrearSut(Options.Create(opciones));

        var resultado = await sut.CalcularAsync(new CalcularIncentivoReglaRequest { DataJson = "{}" });

        Assert.Equal(json, resultado.ResultadoJson);
    }

    [Fact]
    public async Task CalcularAsync_RespuestaVacia_DevuelveObjetoVacio()
    {
        var opciones = new MotorReglasClienteOptions { BaseUrl = "https://motor.test" };
        var handler = CrearHttpMessageHandler(new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("", Encoding.UTF8, "application/json")
        });
        _mockFactory.Setup(f => f.CreateClient("MotorReglas")).Returns(new HttpClient(handler.Object));
        var sut = CrearSut(Options.Create(opciones));

        var resultado = await sut.CalcularAsync(new CalcularIncentivoReglaRequest { DataJson = "{}" });

        Assert.Equal("{}", resultado.ResultadoJson);
    }

    [Fact]
    public async Task CalcularAsync_RespuestaHttpError_LanzaHttpRequestException()
    {
        var opciones = new MotorReglasClienteOptions { BaseUrl = "https://motor.test" };
        var handler = CrearHttpMessageHandler(new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.InternalServerError,
            Content = new StringContent("error", Encoding.UTF8, "text/plain")
        });
        _mockFactory.Setup(f => f.CreateClient("MotorReglas")).Returns(new HttpClient(handler.Object));
        var sut = CrearSut(Options.Create(opciones));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            sut.CalcularAsync(new CalcularIncentivoReglaRequest { DataJson = "{}" }));
    }

    [Fact]
    public async Task CalcularAsync_JsonRespuestaInvalido_RegistraErrorYDevuelveTextoOriginal()
    {
        var opciones = new MotorReglasClienteOptions { BaseUrl = "https://motor.test" };
        const string textoMalformado = "no-es-json{{{";
        var handler = CrearHttpMessageHandler(new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(textoMalformado, Encoding.UTF8, "application/json")
        });
        _mockFactory.Setup(f => f.CreateClient("MotorReglas")).Returns(new HttpClient(handler.Object));
        var sut = CrearSut(Options.Create(opciones));

        var resultado = await sut.CalcularAsync(new CalcularIncentivoReglaRequest { DataJson = "{}" });

        Assert.Equal(textoMalformado, resultado.ResultadoJson);
        _mockLogger.Verify(
            x => x.Error(
                It.Is<string>(m => m.Contains("MotorReglas", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task CalcularAsync_CuerpoPostEsDataJsonUtf8Json()
    {
        var opciones = new MotorReglasClienteOptions { BaseUrl = "https://motor.test" };
        const string data = """{"a":2}""";
        string? cuerpoLeidoEnEnvio = null;
        string? mediaTypeEnEnvio = null;
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) =>
            {
                if (req.Content == null)
                {
                    return;
                }

                cuerpoLeidoEnEnvio = req.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                mediaTypeEnEnvio = req.Content.Headers.ContentType?.MediaType;
            })
            .ReturnsAsync(
                new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent("{}", Encoding.UTF8, "application/json")
                });
        _mockFactory.Setup(f => f.CreateClient("MotorReglas")).Returns(new HttpClient(handler.Object));
        var sut = CrearSut(Options.Create(opciones));

        await sut.CalcularAsync(new CalcularIncentivoReglaRequest { DataJson = data });

        Assert.Equal(data, cuerpoLeidoEnEnvio);
        Assert.Equal("application/json", mediaTypeEnEnvio);
    }

    private static Mock<HttpMessageHandler> CrearHttpMessageHandler(HttpResponseMessage respuesta)
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(respuesta);
        return handler;
    }
}
