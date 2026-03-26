using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.PruebasUnitarias.Helpers;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioConexionExterna"/>.
/// </summary>
public class ServicioConexionExternaPruebasUnitarias
{
    private readonly Mock<IHttpClientFactory> _mockHttpClientFactory;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioConexionExternaPruebasUnitarias()
    {
        _mockHttpClientFactory = new Mock<IHttpClientFactory>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ServicioConexionExterna CrearServicio(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILoggerPort logger)
    {
        return new ServicioConexionExterna(httpClientFactory, configuration, logger);
    }

    private void ConfigurarHttpClientFactory(HttpResponseMessage respuestaMock, string nombreCliente = "ConexionExternaApi")
    {
        var handler = new MockHttpMessageHandler(_ => Task.FromResult(respuestaMock));
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient(nombreCliente))
            .Returns(httpClient);
    }

    private void ConfigurarBaseUrl(string baseUrl = "https://api-conexion-externa.test/")
    {
        _mockConfiguration
            .Setup(c => c["ConexionExternaApi:BaseUrl"])
            .Returns(baseUrl);
    }

    [Fact]
    public void Constructor_ConHttpClientFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(null!, _mockConfiguration.Object, _mockLogger.Object));

        Assert.Equal("httpClientFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(_mockHttpClientFactory.Object, null!, _mockLogger.Object));

        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarGetAsync_ConUrlNula_DeberiaLanzarArgumentException()
    {
        ConfigurarHttpClientFactory(new HttpResponseMessage(HttpStatusCode.OK));
        ConfigurarBaseUrl();
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            servicio.EjecutarGetAsync(null!));

        Assert.Equal("url", ex.ParamName);
        Assert.False(string.IsNullOrWhiteSpace(ex.Message));
    }

    [Fact]
    public async Task EjecutarGetAsync_ConUrlVacia_DeberiaLanzarArgumentException()
    {
        ConfigurarHttpClientFactory(new HttpResponseMessage(HttpStatusCode.OK));
        ConfigurarBaseUrl();
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            servicio.EjecutarGetAsync("   "));

        Assert.Equal("url", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarGetAsync_ConBaseUrlNoConfigurada_DeberiaLanzarInvalidOperationException()
    {
        ConfigurarHttpClientFactory(new HttpResponseMessage(HttpStatusCode.OK));
        _mockConfiguration.Setup(c => c["ConexionExternaApi:BaseUrl"]).Returns((string?)null);
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.EjecutarGetAsync("https://api-externa.test/endpoint"));

        Assert.Contains("ConexionExternaApi:BaseUrl", ex.Message);
    }

    [Fact]
    public async Task EjecutarPostAsync_ConUrlNula_DeberiaLanzarArgumentException()
    {
        ConfigurarHttpClientFactory(new HttpResponseMessage(HttpStatusCode.OK));
        ConfigurarBaseUrl();
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            servicio.EjecutarPostAsync(null!));

        Assert.Equal("url", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarPostAsync_ConBaseUrlNoConfigurada_DeberiaLanzarInvalidOperationException()
    {
        ConfigurarHttpClientFactory(new HttpResponseMessage(HttpStatusCode.OK));
        _mockConfiguration.Setup(c => c["ConexionExternaApi:BaseUrl"]).Returns((string?)null);
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.EjecutarPostAsync("https://api-externa.test/endpoint"));

        Assert.Contains("ConexionExternaApi:BaseUrl", ex.Message);
    }

    [Fact]
    public async Task EjecutarGetAsync_ConRespuestaExitosa_DeberiaRetornarLlamadaExternaRespuesta()
    {
        var contenidoRespuesta = "{\"status\":true,\"data\":[]}";
        var respuestaMock = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(contenidoRespuesta, Encoding.UTF8, "application/json")
        };
        respuestaMock.Headers.Add("X-Custom-Header", "valor-test");

        ConfigurarHttpClientFactory(respuestaMock);
        ConfigurarBaseUrl();
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);

        var resultado = await servicio.EjecutarGetAsync("https://api-externa.test/endpoint");

        Assert.NotNull(resultado);
        Assert.Equal(200, resultado.CodigoEstado);
        Assert.Equal(contenidoRespuesta, resultado.Contenido);
        Assert.Equal("application/json", resultado.TipoContenido);
        Assert.Contains("X-Custom-Header", resultado.Encabezados.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarGetAsync_ConEncabezados_DeberiaIncluirlosEnRequest()
    {
        var contenidoRespuesta = "{\"status\":true}";
        var respuestaMock = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(contenidoRespuesta, Encoding.UTF8, "application/json")
        };

        HttpRequestMessage? requestCapturado = null;
        var handler = new MockHttpMessageHandler(request =>
        {
            requestCapturado = request;
            return Task.FromResult(respuestaMock);
        });
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExternaApi"))
            .Returns(httpClient);

        ConfigurarBaseUrl();
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);
        var encabezados = new Dictionary<string, string>
        {
            { "Authorization", "Bearer token-test" },
            { "X-Custom", "valor-test" }
        };

        await servicio.EjecutarGetAsync("https://api-externa.test/endpoint", encabezados);

        Assert.NotNull(requestCapturado);
        var requestBody = await requestCapturado.Content!.ReadAsStringAsync();
        Assert.False(string.IsNullOrWhiteSpace(requestBody));
        var requestJson = JsonSerializer.Deserialize<JsonElement>(requestBody);
        Assert.True(requestJson.TryGetProperty("encabezados", out var encabezadosJson));
        Assert.True(encabezadosJson.TryGetProperty("Authorization", out var authProp));
        Assert.Equal("Bearer token-test", authProp.GetString());
    }

    [Fact]
    public async Task EjecutarPostAsync_ConCuerpo_DeberiaIncluirloEnRequest()
    {
        var contenidoRespuesta = "{\"status\":true}";
        var respuestaMock = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(contenidoRespuesta, Encoding.UTF8, "application/json")
        };

        HttpRequestMessage? requestCapturado = null;
        var handler = new MockHttpMessageHandler(request =>
        {
            requestCapturado = request;
            return Task.FromResult(respuestaMock);
        });
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExternaApi"))
            .Returns(httpClient);

        ConfigurarBaseUrl();
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);
        var cuerpo = "{\"campo\":\"valor\"}";

        await servicio.EjecutarPostAsync("https://api-externa.test/endpoint", cuerpo);

        Assert.NotNull(requestCapturado);
        var requestBody = await requestCapturado.Content!.ReadAsStringAsync();
        var requestJson = JsonSerializer.Deserialize<JsonElement>(requestBody);
        Assert.Equal("POST", requestJson.GetProperty("metodo").GetString());
        Assert.Equal(cuerpo, requestJson.GetProperty("cuerpo").GetString());
    }

    [Fact]
    public async Task EjecutarGetAsync_ConErrorBadGateway_DeberiaLoguearWarning()
    {
        var respuestaMock = new HttpResponseMessage(HttpStatusCode.BadGateway)
        {
            Content = new StringContent("Error de gateway", Encoding.UTF8, "text/plain")
        };

        ConfigurarHttpClientFactory(respuestaMock);
        ConfigurarBaseUrl();
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);

        var resultado = await servicio.EjecutarGetAsync("https://api-externa.test/endpoint");

        Assert.Equal(502, resultado.CodigoEstado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Error al ejecutar llamada externa")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Url"))),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarGetAsync_ConHttpRequestException_DeberiaLoguearErrorYRelanzar()
    {
        var handler = new MockHttpMessageHandler(_ =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("Error de red")));
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExternaApi"))
            .Returns(httpClient);

        ConfigurarBaseUrl();
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            servicio.EjecutarGetAsync("https://api-externa.test/endpoint"));

        Assert.Contains("Error de red", ex.Message);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error de red")),
                It.IsAny<HttpRequestException>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Url"))),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarGetAsync_ConTimeout_DeberiaLoguearWarningYRelanzar()
    {
        var handler = new MockHttpMessageHandler(_ =>
            Task.FromException<HttpResponseMessage>(new TaskCanceledException("Timeout")));
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExternaApi"))
            .Returns(httpClient);

        ConfigurarBaseUrl();
        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<TaskCanceledException>(() =>
            servicio.EjecutarGetAsync("https://api-externa.test/endpoint"));

        Assert.NotNull(ex.Message);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Timeout")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Url"))),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarGetAsync_ConBaseUrlSinBarraFinal_DeberiaAgregarla()
    {
        var contenidoRespuesta = "{\"status\":true}";
        var respuestaMock = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(contenidoRespuesta, Encoding.UTF8, "application/json")
        };

        HttpRequestMessage? requestCapturado = null;
        var handler = new MockHttpMessageHandler(request =>
        {
            requestCapturado = request;
            return Task.FromResult(respuestaMock);
        });
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient("ConexionExternaApi"))
            .Returns(httpClient);

        _mockConfiguration
            .Setup(c => c["ConexionExternaApi:BaseUrl"])
            .Returns("https://api-conexion-externa.test"); // Sin barra final

        var servicio = CrearServicio(_mockHttpClientFactory.Object, _mockConfiguration.Object, _mockLogger.Object);

        await servicio.EjecutarGetAsync("https://api-externa.test/endpoint");

        Assert.NotNull(requestCapturado);
        var requestBody = await requestCapturado.Content!.ReadAsStringAsync();
        var requestJson = JsonSerializer.Deserialize<JsonElement>(requestBody);
        var urlEsperada = "https://api-conexion-externa.test/api/conexion-externa/v1/llamar";
        Assert.Equal(urlEsperada, requestCapturado.RequestUri!.ToString());
    }
}
