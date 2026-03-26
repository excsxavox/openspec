using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioImagenes"/>.
/// </summary>
public class ServicioImagenesPruebasUnitarias
{
    private const string UrlCdn = "https://cdn.test/";
    private const string NombreSecretoBlobTest = "BlobStorageConnectionSecret-Test";
    // Connection string válido (formato emulador Azurite) para que BlobServiceClient no lance al construir.
    private const string ConnectionStringBlob = "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://127.0.0.1:10000/devstoreaccount1;";

    private static IConfiguration CrearConfiguration(string cdnSecretName = "CDNSecret", string urlMarcaAgua = "", string blobStorageConnectionSecretName = NombreSecretoBlobTest)
    {
        var dict = new Dictionary<string, string?>
        {
            ["KeyVault:CDNBaseUrlSecret"] = cdnSecretName,
            ["KeyVault:BlobStorageConnectionSecret"] = blobStorageConnectionSecretName,
            ["BlobStorage:UrlMarcaAgua"] = urlMarcaAgua
        };
        return new ConfigurationBuilder().AddInMemoryCollection(dict!).Build();
    }

    private static (Mock<IServicioKeyVault>, Mock<ILoggerPort>, Mock<IHttpClientFactory>) CrearMocksParaConstructor(string cdnUrl = UrlCdn, string nombreSecretoBlob = NombreSecretoBlobTest)
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync((string nombre) =>
                nombre == nombreSecretoBlob ? ConnectionStringBlob : cdnUrl);
        var mockLogger = new Mock<ILoggerPort>();
        var mockHttp = new Mock<IHttpClientFactory>();
        return (mockKeyVault, mockLogger, mockHttp);
    }

    private static ServicioImagenes CrearServicioImagenes(
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        ILoggerPort logger,
        IHostEnvironment environment,
        IHttpClientFactory httpClientFactory)
    {
        return new ServicioImagenes(configuration, servicioKeyVault, logger, environment, httpClientFactory);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var (mockKeyVault, _, mockHttp) = CrearMocksParaConstructor();
        var mockEnv = new Mock<IHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns(Environments.Development);

        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicioImagenes(
                CrearConfiguration(),
                mockKeyVault.Object,
                null!,
                mockEnv.Object,
                mockHttp.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConHttpClientFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var (mockKeyVault, mockLogger, _) = CrearMocksParaConstructor();
        var mockEnv = new Mock<IHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns(Environments.Development);

        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicioImagenes(
                CrearConfiguration(),
                mockKeyVault.Object,
                mockLogger.Object,
                mockEnv.Object,
                null!));

        Assert.Equal("httpClientFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_EnDevelopmentConKeyVaultYConfigValidos_DeberiaInstanciarse()
    {
        var (mockKeyVault, mockLogger, mockHttp) = CrearMocksParaConstructor();
        var mockEnv = new Mock<IHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns(Environments.Development);
        var config = CrearConfiguration();

        var servicio = CrearServicioImagenes(config, mockKeyVault.Object, mockLogger.Object, mockEnv.Object, mockHttp.Object);

        Assert.NotNull(servicio);
    }

    [Fact]
    public void ObtenerUrlBaseCdn_DespuesDeConstruccion_DeberiaRetornarUrlConfigurada()
    {
        var (mockKeyVault, mockLogger, mockHttp) = CrearMocksParaConstructor("https://cdn.ejemplo.com/");
        var mockEnv = new Mock<IHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns(Environments.Development);
        var servicio = CrearServicioImagenes(CrearConfiguration(), mockKeyVault.Object, mockLogger.Object, mockEnv.Object, mockHttp.Object);

        var url = servicio.ObtenerUrlBaseCdn();

        Assert.Equal("https://cdn.ejemplo.com/", url);
    }

    [Fact]
    public void ObtenerUrlMarcaAgua_DespuesDeConstruccion_DeberiaRetornarValorDeConfig()
    {
        var (mockKeyVault, mockLogger, mockHttp) = CrearMocksParaConstructor();
        var mockEnv = new Mock<IHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns(Environments.Development);
        var config = CrearConfiguration(urlMarcaAgua: "https://marca.test/agua.png");
        var servicio = CrearServicioImagenes(config, mockKeyVault.Object, mockLogger.Object, mockEnv.Object, mockHttp.Object);

        var url = servicio.ObtenerUrlMarcaAgua();

        Assert.Equal("https://marca.test/agua.png", url);
    }

    [Fact]
    public async Task DescargarImagenComoBase64Async_ConUrlVacia_DeberiaRetornarCadenaVacia()
    {
        var (mockKeyVault, mockLogger, mockHttp) = CrearMocksParaConstructor();
        var mockEnv = new Mock<IHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns(Environments.Development);
        var servicio = CrearServicioImagenes(CrearConfiguration(), mockKeyVault.Object, mockLogger.Object, mockEnv.Object, mockHttp.Object);

        var resultado = await servicio.DescargarImagenComoBase64Async("");
        Assert.Equal("", resultado);

        resultado = await servicio.DescargarImagenComoBase64Async("   ");
        Assert.Equal("", resultado);
    }

    [Fact]
    public async Task DescargarImagenComoBase64Async_ConDataUri_DeberiaRetornarElMismoValorSinDescargar()
    {
        var (mockKeyVault, mockLogger, mockHttp) = CrearMocksParaConstructor();
        var mockEnv = new Mock<IHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns(Environments.Development);
        var servicio = CrearServicioImagenes(CrearConfiguration(), mockKeyVault.Object, mockLogger.Object, mockEnv.Object, mockHttp.Object);
        const string dataUri = "data:image/png;base64,iVBORw0KGgo=";

        var resultado = await servicio.DescargarImagenComoBase64Async(dataUri);

        Assert.Equal(dataUri, resultado);
        mockHttp.Verify(f => f.CreateClient(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ProcesarImagenesEnHtmlAsync_ConHtmlVacio_DeberiaRetornarElMismoValor()
    {
        var (mockKeyVault, mockLogger, mockHttp) = CrearMocksParaConstructor();
        var mockEnv = new Mock<IHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns(Environments.Development);
        var servicio = CrearServicioImagenes(CrearConfiguration(), mockKeyVault.Object, mockLogger.Object, mockEnv.Object, mockHttp.Object);

        var resultado = await servicio.ProcesarImagenesEnHtmlAsync("");
        Assert.Equal("", resultado);

        resultado = await servicio.ProcesarImagenesEnHtmlAsync(null!);
        Assert.Null(resultado);
    }
}
