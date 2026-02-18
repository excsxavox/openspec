using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.PruebasUnitarias.Helpers;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioPagosInstalmentos"/>.
/// </summary>
public class ServicioPagosInstalmentosPruebasUnitarias
{
    private readonly Mock<IHttpClientFactory> _mockHttpClientFactory;
    private readonly Mock<IOptions<AffinityClienteOptions>> _mockOpcionesAffinity;
    private readonly Mock<IAffinityClientePort> _mockAffinityCliente;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioPagosInstalmentosPruebasUnitarias()
    {
        _mockHttpClientFactory = new Mock<IHttpClientFactory>();
        _mockOpcionesAffinity = new Mock<IOptions<AffinityClienteOptions>>();
        _mockAffinityCliente = new Mock<IAffinityClientePort>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ServicioPagosInstalmentos CrearServicio(
        IHttpClientFactory httpClientFactory,
        IOptions<AffinityClienteOptions> opcionesAffinity,
        IAffinityClientePort affinityCliente,
        ILoggerPort logger)
    {
        return new ServicioPagosInstalmentos(httpClientFactory, opcionesAffinity, affinityCliente, logger);
    }

    private void ConfigurarOpcionesAffinity(string baseUrl = "https://api-affinity.test/")
    {
        var opciones = new AffinityClienteOptions { BaseUrl = baseUrl };
        _mockOpcionesAffinity.Setup(o => o.Value).Returns(opciones);
    }

    private void ConfigurarTokenAffinity(string token = "token-test-123")
    {
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
    }

    private void ConfigurarHttpClientFactory(HttpResponseMessage respuestaMock)
    {
        var handler = new MockHttpMessageHandler(_ => Task.FromResult(respuestaMock));
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient())
            .Returns(httpClient);
    }

    [Fact]
    public void Constructor_ConHttpClientFactoryNull_DeberiaLanzarArgumentNullException()
    {
        ConfigurarOpcionesAffinity();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(null!, _mockOpcionesAffinity.Object, _mockAffinityCliente.Object, _mockLogger.Object));

        Assert.Equal("httpClientFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesAffinityNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(_mockHttpClientFactory.Object, null!, _mockAffinityCliente.Object, _mockLogger.Object));

        Assert.Equal("opcionesAffinity", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConAffinityClienteNull_DeberiaLanzarArgumentNullException()
    {
        ConfigurarOpcionesAffinity();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(_mockHttpClientFactory.Object, _mockOpcionesAffinity.Object, null!, _mockLogger.Object));

        Assert.Equal("affinityCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        ConfigurarOpcionesAffinity();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(_mockHttpClientFactory.Object, _mockOpcionesAffinity.Object, _mockAffinityCliente.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConIdContratoVacio_DeberiaRetornarNullYLoguearWarning()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();
        ConfigurarHttpClientFactory(new HttpResponseMessage(HttpStatusCode.OK));
        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("   ");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("ID de contrato vacío")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdContrato"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConErrorDeAutenticacion_DeberiaRetornarNullYLoguearError()
    {
        ConfigurarOpcionesAffinity();
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de autenticación"));

        ConfigurarHttpClientFactory(new HttpResponseMessage(HttpStatusCode.OK));
        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("CONTRACT123");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al autenticar con Affinity")),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdContrato"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConBaseUrlVacia_DeberiaLanzarInvalidOperationException()
    {
        var opciones = new AffinityClienteOptions { BaseUrl = string.Empty };
        _mockOpcionesAffinity.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();
        ConfigurarHttpClientFactory(new HttpResponseMessage(HttpStatusCode.OK));

        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerPagosInstalmentosAsync("CONTRACT123"));

        Assert.Contains("AffinityClienteOptions.BaseUrl", ex.Message);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRespuestaExitosa_DeberiaRetornarPagosInstalmentos()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var pagosEsperados = new PagosInstalmentosExternoDto
        {
            Total = 1000m,
            TotalPaid = 500m,
            TotalCreditNote = 0m,
            Installments = new List<InstalmentoExternoDto>
            {
                new()
                {
                    PaymentInstallmentId = 1,
                    ContractId = 123,
                    PaymentInstallmentNumber = 1,
                    InstallmentAmount = 500m,
                    InstallmentStatusName = "Pagado"
                }
            }
        };

        var respuestaWrapper = new
        {
            status = true,
            data = pagosEsperados
        };

        var respuestaJson = JsonSerializer.Serialize(respuestaWrapper, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var respuestaMock = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(respuestaJson, Encoding.UTF8, "application/json")
        };

        HttpRequestMessage? requestCapturado = null;
        var handler = new MockHttpMessageHandler(request =>
        {
            requestCapturado = request;
            return Task.FromResult(respuestaMock);
        });
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient())
            .Returns(httpClient);

        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("CONTRACT123");

        Assert.NotNull(resultado);
        Assert.Equal(1000m, resultado.Total);
        Assert.Equal(500m, resultado.TotalPaid);
        Assert.Single(resultado.Installments);
        Assert.NotNull(requestCapturado);
        Assert.NotNull(requestCapturado.Headers.Authorization);
        Assert.Equal("Bearer token-test-123", requestCapturado.Headers.Authorization.ToString());
        _mockAffinityCliente.Verify(a => a.AutenticarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRespuesta404_DeberiaRetornarNullYLoguearInfo()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent("Not Found", Encoding.UTF8, "text/plain")
        };

        ConfigurarHttpClientFactory(respuestaMock);
        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("CONTRACT123");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(s => s.Contains("No se encontraron pagos")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdContrato"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRespuesta500_DeberiaRetornarNullYLoguearWarning()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Internal Server Error", Encoding.UTF8, "text/plain")
        };

        ConfigurarHttpClientFactory(respuestaMock);
        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("CONTRACT123");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Error al consultar pagos")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("StatusCode"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRespuestaStatusFalse_DeberiaRetornarNullYLoguearWarning()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaJson = JsonSerializer.Serialize(new
        {
            status = false,
            message = "Error al procesar",
            error = new { message = "Error específico" }
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        var respuestaMock = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(respuestaJson, Encoding.UTF8, "application/json")
        };

        ConfigurarHttpClientFactory(respuestaMock);
        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("CONTRACT123");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("status false")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Status"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConRespuestaNula_DeberiaRetornarNullYLoguearWarning()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("null", Encoding.UTF8, "application/json")
        };

        ConfigurarHttpClientFactory(respuestaMock);
        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("CONTRACT123");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Respuesta nula")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdContrato"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConErrorDeDeserializacion_DeberiaRetornarNullYLoguearError()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{json inválido}", Encoding.UTF8, "application/json")
        };

        ConfigurarHttpClientFactory(respuestaMock);
        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("CONTRACT123");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al deserializar respuesta")),
                It.IsAny<JsonException>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdContrato"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConHttpRequestException_DeberiaRetornarNullYLoguearError()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var handler = new MockHttpMessageHandler(_ =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("Error de red")));
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient())
            .Returns(httpClient);

        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("CONTRACT123");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error de red")),
                It.IsAny<HttpRequestException>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdContrato"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConTimeout_DeberiaRetornarNullYLoguearWarning()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var handler = new MockHttpMessageHandler(_ =>
            Task.FromException<HttpResponseMessage>(new TaskCanceledException("Timeout")));
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient())
            .Returns(httpClient);

        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerPagosInstalmentosAsync("CONTRACT123");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Timeout")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdContrato"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentosAsync_ConBaseUrlSinBarraFinal_DeberiaAgregarla()
    {
        ConfigurarOpcionesAffinity("https://api-affinity.test"); // Sin barra final
        ConfigurarTokenAffinity();

        var respuestaJson = JsonSerializer.Serialize(new { status = true, data = (PagosInstalmentosExternoDto?)null });
        var respuestaMock = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(respuestaJson, Encoding.UTF8, "application/json")
        };

        HttpRequestMessage? requestCapturado = null;
        var handler = new MockHttpMessageHandler(request =>
        {
            requestCapturado = request;
            return Task.FromResult(respuestaMock);
        });
        var httpClient = new HttpClient(handler);
        _mockHttpClientFactory
            .Setup(f => f.CreateClient())
            .Returns(httpClient);

        var servicio = CrearServicio(
            _mockHttpClientFactory.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        await servicio.ObtenerPagosInstalmentosAsync("CONTRACT123");

        Assert.NotNull(requestCapturado);
        Assert.Equal("https://api-affinity.test/api/sales/PaymentInstallments/CONTRACT123", requestCapturado.RequestUri!.ToString());
    }
}
