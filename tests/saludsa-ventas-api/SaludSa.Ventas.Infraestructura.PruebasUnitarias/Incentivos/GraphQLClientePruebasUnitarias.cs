using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Infraestructura.Incentivos;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Incentivos;

/// <summary>
/// Pruebas unitarias para <see cref="GraphQLCliente"/>.
/// </summary>
public class GraphQLClientePruebasUnitarias
{
    private static IOptions<ResumenIncentivosFunctionOpciones> OpcionesConBaseUrl(string baseUrl = "https://graphql.test")
    {
        var opts = new ResumenIncentivosFunctionOpciones { BaseUrl = baseUrl };
        return Options.Create(opts);
    }

    private static IConfiguration ConfiguracionVacia()
    {
        return new ConfigurationBuilder().Build();
    }

    [Fact]
    public void Constructor_ConHttpClientNull_DeberiaLanzarArgumentNullException()
    {
        var config = ConfiguracionVacia();
        var keyVault = Mock.Of<IServicioKeyVault>();
        var logger = Mock.Of<ILoggerPort>();
        Assert.Throws<ArgumentNullException>(() =>
            new GraphQLCliente(null!, OpcionesConBaseUrl(), config, keyVault, logger));
    }

    [Fact]
    public void Constructor_ConOpcionesNull_DeberiaLanzarArgumentNullException()
    {
        var client = new HttpClient();
        var config = ConfiguracionVacia();
        var keyVault = Mock.Of<IServicioKeyVault>();
        var logger = Mock.Of<ILoggerPort>();
        Assert.Throws<ArgumentNullException>(() =>
            new GraphQLCliente(client, null!, config, keyVault, logger));
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var client = new HttpClient();
        var config = ConfiguracionVacia();
        var keyVault = Mock.Of<IServicioKeyVault>();
        Assert.Throws<ArgumentNullException>(() =>
            new GraphQLCliente(client, OpcionesConBaseUrl(), config, keyVault, null!));
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuesta200YBody_DeberiaDevolverCuerpoDeRespuesta()
    {
        var cuerpoEsperado = "{\"data\":{\"resumen\":[]}}";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, cuerpoEsperado);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://graphql.test/") };
        var config = ConfiguracionVacia();
        var keyVault = Mock.Of<IServicioKeyVault>();
        var sut = new GraphQLCliente(httpClient, OpcionesConBaseUrl("https://graphql.test"), config, keyVault, Mock.Of<ILoggerPort>());

        var resultado = await sut.EjecutarAsync(
            "",
            "query { resumen }",
            new Dictionary<string, object?>(),
            "Resumen",
            CancellationToken.None);

        Assert.Equal(cuerpoEsperado, resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConRutaRelativaNoVacia_DeberiaIncluirRutaEnRequest()
    {
        var cuerpoEsperado = "{\"data\":{}}";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, cuerpoEsperado);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };
        var config = ConfiguracionVacia();
        var keyVault = Mock.Of<IServicioKeyVault>();
        var sut = new GraphQLCliente(httpClient, OpcionesConBaseUrl("https://api.test"), config, keyVault, Mock.Of<ILoggerPort>());

        var resultado = await sut.EjecutarAsync(
            "api/graphql",
            "query { x }",
            new Dictionary<string, object?>(),
            null,
            CancellationToken.None);

        Assert.Equal(cuerpoEsperado, resultado);
        Assert.True(handler.LastRequest?.RequestUri?.ToString().Contains("api/graphql") == true);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaNoExitosa_DeberiaLanzarHttpRequestException()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.InternalServerError, "Error");
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://graphql.test/") };
        var config = ConfiguracionVacia();
        var keyVault = Mock.Of<IServicioKeyVault>();
        var sut = new GraphQLCliente(httpClient, OpcionesConBaseUrl("https://graphql.test"), config, keyVault, Mock.Of<ILoggerPort>());

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            sut.EjecutarAsync("", "query {}", new Dictionary<string, object?>(), null, CancellationToken.None));
    }

    [Fact]
    public void Constructor_ConBaseUrlVaciaYUrlEnConfig_DeberiaUsarUrlDeConfigParaBaseAddress()
    {
        var opts = new ResumenIncentivosFunctionOpciones { BaseUrl = "" };
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [ResumenIncentivosFunctionOpciones.FunctionsBaseUrlConfigKey] = "https://graphql-desde-config.com"
            })
            .Build();
        var keyVault = Mock.Of<IServicioKeyVault>();
        var httpClient = new HttpClient();

        var sut = new GraphQLCliente(httpClient, Options.Create(opts), config, keyVault, Mock.Of<ILoggerPort>());

        Assert.NotNull(httpClient.BaseAddress);
        Assert.Contains("graphql-desde-config.com", httpClient.BaseAddress!.ToString());
    }

    /// <summary>
    /// Handler HTTP fake que devuelve un código y cuerpo configurados y guarda la última petición.
    /// </summary>
    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly string _content;

        internal HttpRequestMessage? LastRequest { get; private set; }

        public FakeHttpMessageHandler(HttpStatusCode statusCode, string content)
        {
            _statusCode = statusCode;
            _content = content;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            var response = new HttpResponseMessage(_statusCode) { Content = new StringContent(_content) };
            return Task.FromResult(response);
        }
    }
}
