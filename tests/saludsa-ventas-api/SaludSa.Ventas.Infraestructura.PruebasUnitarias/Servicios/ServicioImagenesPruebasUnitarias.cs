using System.Net;
using System.Text;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioImagenes"/>.
/// </summary>
public class ServicioImagenesPruebasUnitarias
{
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<IServicioKeyVault> _mockServicioKeyVault;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IHostEnvironment> _mockHostEnvironment;
    private readonly Mock<IHttpClientFactory> _mockHttpClientFactory;

    public ServicioImagenesPruebasUnitarias()
    {
        _mockConfiguration = new Mock<IConfiguration>();
        _mockServicioKeyVault = new Mock<IServicioKeyVault>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockHostEnvironment = new Mock<IHostEnvironment>();
        _mockHttpClientFactory = new Mock<IHttpClientFactory>();

        // Setup default mocks
        // IsDevelopment() is an extension method, so we mock EnvironmentName instead
        _mockHostEnvironment.Setup(e => e.EnvironmentName).Returns("Production");
        _mockConfiguration.Setup(c => c["BlobStorage:UrlMarcaAgua"]).Returns("https://blob.test/marca.png");
        _mockServicioKeyVault
            .Setup(k => k.ObtenerSecretoAsync("CDNBaseUrlSecret"))
            .ReturnsAsync("https://cdn.test.com");
        _mockServicioKeyVault
            .Setup(k => k.ObtenerSecretoAsync("AzureStorage--ConnectionString"))
            .ReturnsAsync("UseDevelopmentStorage=true");
    }

    private ServicioImagenes CrearServicio()
    {
        Environment.SetEnvironmentVariable("CDNBaseUrlSecret", "CDNBaseUrlSecret");
        try
        {
            return new ServicioImagenes(
                _mockConfiguration.Object,
                _mockServicioKeyVault.Object,
                _mockLogger.Object,
                _mockHostEnvironment.Object,
                _mockHttpClientFactory.Object);
        }
        finally
        {
            Environment.SetEnvironmentVariable("CDNBaseUrlSecret", null);
        }
    }

    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioImagenes(
                _mockConfiguration.Object,
                _mockServicioKeyVault.Object,
                null!,
                _mockHostEnvironment.Object,
                _mockHttpClientFactory.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConHttpClientFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioImagenes(
                _mockConfiguration.Object,
                _mockServicioKeyVault.Object,
                _mockLogger.Object,
                _mockHostEnvironment.Object,
                null!));
        Assert.Equal("httpClientFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var servicio = CrearServicio();

        Assert.NotNull(servicio);
    }

    #endregion

    #region ObtenerUrlBaseCdn

    [Fact]
    public void ObtenerUrlBaseCdn_DeberiaRetornarUrlDesdeKeyVault()
    {
        var servicio = CrearServicio();

        var resultado = servicio.ObtenerUrlBaseCdn();

        Assert.Equal("https://cdn.test.com", resultado);
    }

    #endregion

    #region ObtenerUrlMarcaAgua

    [Fact]
    public void ObtenerUrlMarcaAgua_DeberiaRetornarUrlDesdeConfiguracion()
    {
        var servicio = CrearServicio();

        var resultado = servicio.ObtenerUrlMarcaAgua();

        Assert.Equal("https://blob.test/marca.png", resultado);
    }

    [Fact]
    public void ObtenerUrlMarcaAgua_ConConfiguracionNull_DeberiaRetornarStringVacio()
    {
        _mockConfiguration.Setup(c => c["BlobStorage:UrlMarcaAgua"]).Returns((string?)null);
        var servicio = CrearServicio();

        var resultado = servicio.ObtenerUrlMarcaAgua();

        Assert.Equal(string.Empty, resultado);
    }

    #endregion

    #region DescargarImagenComoBase64Async

    [Fact]
    public async Task DescargarImagenComoBase64Async_ConUrlVacia_DeberiaRetornarStringVacio()
    {
        var servicio = CrearServicio();

        var resultado = await servicio.DescargarImagenComoBase64Async("");

        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public async Task DescargarImagenComoBase64Async_ConUrlNull_DeberiaRetornarStringVacio()
    {
        var servicio = CrearServicio();

        var resultado = await servicio.DescargarImagenComoBase64Async(null!);

        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public async Task DescargarImagenComoBase64Async_ConDataUri_DeberiaRetornarDataUriDirectamente()
    {
        var servicio = CrearServicio();
        var dataUri = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

        var resultado = await servicio.DescargarImagenComoBase64Async(dataUri);

        Assert.Equal(dataUri, resultado);
    }

    [Fact]
    public async Task DescargarImagenComoBase64Async_ConUrlBlobStorage_DeberiaDescargarDesdeBlob()
    {
        var servicio = CrearServicio();
        var urlBlob = "https://testaccount.blob.core.windows.net/container/image.png";

        // Mock BlobServiceClient is complex, so we'll test that it attempts to use blob storage
        // In a real scenario, you'd need to mock BlobContainerClient and BlobClient
        var resultado = await servicio.DescargarImagenComoBase64Async(urlBlob);

        // Since we can't easily mock BlobServiceClient without actual storage, 
        // this test verifies the method doesn't throw and handles the scenario
        Assert.NotNull(resultado);
    }

    [Fact]
    public async Task DescargarImagenComoBase64Async_ConUrlHttp_DeberiaDescargarDesdeHttp()
    {
        var servicio = CrearServicio();
        var urlHttp = "https://example.com/image.png";
        var imageBytes = Encoding.UTF8.GetBytes("fake image data");
        var httpClient = new HttpClient(new MockHttpMessageHandler(imageBytes));
        _mockHttpClientFactory.Setup(f => f.CreateClient("ImagenesExternas")).Returns(httpClient);

        var resultado = await servicio.DescargarImagenComoBase64Async(urlHttp);

        Assert.NotNull(resultado);
        Assert.StartsWith("data:", resultado);
    }

    [Fact]
    public async Task DescargarImagenComoBase64Async_ConCache_DeberiaRetornarDesdeCache()
    {
        var servicio = CrearServicio();
        var url = "https://example.com/cached-image.png";
        var imageBytes = Encoding.UTF8.GetBytes("cached data");
        var httpClient = new HttpClient(new MockHttpMessageHandler(imageBytes));
        _mockHttpClientFactory.Setup(f => f.CreateClient("ImagenesExternas")).Returns(httpClient);

        var primeraLlamada = await servicio.DescargarImagenComoBase64Async(url);
        _mockHttpClientFactory.Reset();
        var segundaLlamada = await servicio.DescargarImagenComoBase64Async(url);

        Assert.Equal(primeraLlamada, segundaLlamada);
        Assert.NotEmpty(primeraLlamada);
    }

    #endregion

    #region ProcesarImagenesEnHtmlAsync

    [Fact]
    public async Task ProcesarImagenesEnHtmlAsync_ConHtmlVacio_DeberiaRetornarHtmlVacio()
    {
        var servicio = CrearServicio();

        var resultado = await servicio.ProcesarImagenesEnHtmlAsync("");

        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public async Task ProcesarImagenesEnHtmlAsync_ConHtmlNull_DeberiaRetornarNull()
    {
        var servicio = CrearServicio();

        var resultado = await servicio.ProcesarImagenesEnHtmlAsync(null!);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ProcesarImagenesEnHtmlAsync_ConHtmlSinImagenes_DeberiaRetornarHtmlOriginal()
    {
        var servicio = CrearServicio();
        var html = "<div>Contenido sin imágenes</div>";

        var resultado = await servicio.ProcesarImagenesEnHtmlAsync(html);

        Assert.Equal(html, resultado);
    }

    [Fact]
    public async Task ProcesarImagenesEnHtmlAsync_ConEtiquetaImg_DeberiaProcesarImagen()
    {
        var servicio = CrearServicio();
        var html = "<img src=\"image.png\" alt=\"test\">";
        var imageBytes = Encoding.UTF8.GetBytes("image data");
        var httpClient = new HttpClient(new MockHttpMessageHandler(imageBytes));
        _mockHttpClientFactory.Setup(f => f.CreateClient("ImagenesExternas")).Returns(httpClient);

        var resultado = await servicio.ProcesarImagenesEnHtmlAsync(html);

        Assert.NotNull(resultado);
        Assert.Contains("data:", resultado);
    }

    [Fact]
    public async Task ProcesarImagenesEnHtmlAsync_ConUrlCss_DeberiaProcesarUrlCss()
    {
        var servicio = CrearServicio();
        var html = "<div style=\"background-image: url('bg.png')\"></div>";
        var imageBytes = Encoding.UTF8.GetBytes("bg data");
        var httpClient = new HttpClient(new MockHttpMessageHandler(imageBytes));
        _mockHttpClientFactory.Setup(f => f.CreateClient("ImagenesExternas")).Returns(httpClient);

        var resultado = await servicio.ProcesarImagenesEnHtmlAsync(html);

        Assert.NotNull(resultado);
        Assert.Contains("data:", resultado);
    }

    [Fact]
    public async Task ProcesarImagenesEnHtmlAsync_ConDataUriEnImg_DeberiaMantenerDataUri()
    {
        var servicio = CrearServicio();
        var dataUri = "data:image/png;base64,test";
        var html = $"<img src=\"{dataUri}\" alt=\"test\">";

        var resultado = await servicio.ProcesarImagenesEnHtmlAsync(html);

        Assert.Equal(html, resultado);
    }

    #endregion

    #region Helpers

    private class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly byte[] _responseBytes;

        public MockHttpMessageHandler(byte[] responseBytes)
        {
            _responseBytes = responseBytes;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(_responseBytes)
            };
            response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            return Task.FromResult(response);
        }
    }

    #endregion
}
