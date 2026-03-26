using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Infraestructura.Incentivos;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Incentivos;

/// <summary>
/// Handler de prueba que devuelve una respuesta JSON configurable.
/// </summary>
internal sealed class MockHttpMessageHandler : HttpMessageHandler
{
    private readonly HttpStatusCode _statusCode;
    private readonly string _content;

    public MockHttpMessageHandler(HttpStatusCode statusCode, string content)
    {
        _statusCode = statusCode;
        _content = content;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new HttpResponseMessage(_statusCode)
        {
            Content = new StringContent(_content, Encoding.UTF8, "application/json")
        });
    }
}

/// <summary>
/// Pruebas unitarias para <see cref="ResumenIncentivosFunctionCliente"/> (Function/API de resumen de incentivos).
/// </summary>
public class ResumenIncentivosFunctionClientePruebasUnitarias
{
    private readonly Mock<IGraphQLCliente> _mockGraphQLCliente;
    private readonly Mock<IConstruirVariablesGraphQL> _mockConstruirVariables;
    private readonly Mock<IOptions<ResumenIncentivosFunctionOpciones>> _mockOpciones;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<IServicioKeyVault> _mockKeyVault;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ResumenIncentivosFunctionClientePruebasUnitarias()
    {
        _mockGraphQLCliente = new Mock<IGraphQLCliente>();
        _mockConstruirVariables = new Mock<IConstruirVariablesGraphQL>();
        _mockOpciones = new Mock<IOptions<ResumenIncentivosFunctionOpciones>>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockKeyVault = new Mock<IServicioKeyVault>();
        _mockLogger = new Mock<ILoggerPort>();

        _mockOpciones.Setup(o => o.Value).Returns(new ResumenIncentivosFunctionOpciones
        {
            BaseUrl = "https://function.example.com",
            TimeoutSeconds = 30
        });
    }

    private static ResumenIncentivosFunctionCliente CrearCliente(HttpClient httpClient)
    {
        var mockGraphQL = new Mock<IGraphQLCliente>();
        var mockConstruir = new Mock<IConstruirVariablesGraphQL>();
        var mockOpts = new Mock<IOptions<ResumenIncentivosFunctionOpciones>>();
        mockOpts.Setup(o => o.Value).Returns(new ResumenIncentivosFunctionOpciones { BaseUrl = "https://localhost", TimeoutSeconds = 10 });
        var mockConfig = new Mock<IConfiguration>();
        var mockKv = new Mock<IServicioKeyVault>();
        var mockLog = new Mock<ILoggerPort>();
        return new ResumenIncentivosFunctionCliente(
            httpClient,
            mockGraphQL.Object,
            mockConstruir.Object,
            mockOpts.Object,
            mockConfig.Object,
            mockKv.Object,
            mockLog.Object);
    }

    [Fact]
    public void Constructor_ConHttpClientNull_DeberiaLanzarArgumentNullException()
    {
        var client = new HttpClient();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResumenIncentivosFunctionCliente(
                null!,
                _mockGraphQLCliente.Object,
                _mockConstruirVariables.Object,
                _mockOpciones.Object,
                _mockConfiguration.Object,
                _mockKeyVault.Object,
                _mockLogger.Object));
        Assert.Equal("httpClient", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerResumenAsync_ConTipoNoGraphQL_PostJsonYRespuestaArray_DeberiaDevolverLista()
    {
        var jsonArray = """[{"anio":2025,"mes":1,"idVendedor":"b2d43e82-5a1b-4c3d-9e8f-123456789abc","totalVentas":100}]""";
        var handler = new MockHttpMessageHandler(HttpStatusCode.OK, jsonArray);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") };
        var cliente = CrearCliente(httpClient);

        var resultado = await cliente.ObtenerResumenAsync(
            "api/resumen",
            new Dictionary<string, object?>(),
            null,
            null,
            "post",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.True(resultado[0].ContainsKey("anio"));
        Assert.True(resultado[0].ContainsKey("totalVentas"));
    }

    [Fact]
    public async Task ObtenerResumenAsync_ConTipoQueryYQueryGraphQL_DeberiaLlamarGraphQLYDevolverLista()
    {
        var query = "query VentasResumen { ventasResumen(idCompania: $idCompania) { anio mes totalVentas } }";
        var jsonRespuesta = """{"data":{"ventasResumen":[{"anio":2025,"mes":1,"totalVentas":50}]}}""";
        _mockGraphQLCliente
            .Setup(g => g.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, object?>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(jsonRespuesta);
        _mockConstruirVariables
            .Setup(c => c.ConstruirVariables(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .Returns(new Dictionary<string, object?> { ["idCompania"] = Guid.NewGuid().ToString() });

        var httpClient = new HttpClient(new MockHttpMessageHandler(HttpStatusCode.OK, "[]"));
        var cliente = new ResumenIncentivosFunctionCliente(
            httpClient,
            _mockGraphQLCliente.Object,
            _mockConstruirVariables.Object,
            _mockOpciones.Object,
            _mockConfiguration.Object,
            _mockKeyVault.Object,
            _mockLogger.Object);

        var contexto = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["idCompania"] = Guid.NewGuid().ToString() };
        var resultado = await cliente.ObtenerResumenAsync(
            "api/graphql",
            contexto,
            "idCompania",
            query,
            "query",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.True(resultado[0].ContainsKey("anio"));
        Assert.Equal(50m, resultado[0]["totalVentas"]);
    }

    [Fact]
    public async Task ObtenerResumenAsync_ConContextoNull_DeberiaUsarContextoVacio()
    {
        _mockGraphQLCliente
            .Setup(g => g.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, object?>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("""{"data":{"ventasResumen":[]}}""");
        _mockConstruirVariables
            .Setup(c => c.ConstruirVariables(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .Returns(new Dictionary<string, object?>());

        var httpClient = new HttpClient(new MockHttpMessageHandler(HttpStatusCode.OK, "[]"));
        var cliente = new ResumenIncentivosFunctionCliente(
            httpClient,
            _mockGraphQLCliente.Object,
            _mockConstruirVariables.Object,
            _mockOpciones.Object,
            _mockConfiguration.Object,
            _mockKeyVault.Object,
            _mockLogger.Object);

        var resultado = await cliente.ObtenerResumenAsync(
            "api/graphql",
            null!,
            "",
            "query V { ventasResumen { anio } }",
            "query",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerResumenAsync_GraphQLRespuestaSinData_DeberiaDevolverListaVacia()
    {
        _mockGraphQLCliente
            .Setup(g => g.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, object?>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("""{"errors":[{"message":"error"}]}""");
        _mockConstruirVariables
            .Setup(c => c.ConstruirVariables(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .Returns(new Dictionary<string, object?>());

        var httpClient = new HttpClient(new MockHttpMessageHandler(HttpStatusCode.OK, "[]"));
        var cliente = new ResumenIncentivosFunctionCliente(
            httpClient,
            _mockGraphQLCliente.Object,
            _mockConstruirVariables.Object,
            _mockOpciones.Object,
            _mockConfiguration.Object,
            _mockKeyVault.Object,
            _mockLogger.Object);

        var resultado = await cliente.ObtenerResumenAsync(
            "api/graphql",
            new Dictionary<string, object?>(),
            "idCompania",
            "query V { ventasResumen { anio } }",
            "query",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerResumenAsync_ConTipoPostYRespuestaHttpError_DeberiaLanzarErrorOperacionException()
    {
        var handler = new MockHttpMessageHandler(HttpStatusCode.InternalServerError, "Error interno");
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") };
        var cliente = CrearCliente(httpClient);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            cliente.ObtenerResumenAsync(
                "api/resumen",
                new Dictionary<string, object?>(),
                null,
                null,
                "post",
                CancellationToken.None));

        Assert.IsType<HttpRequestException>(ex.InnerException);
        Assert.Contains("resumen de incentivos", ex.Message);
    }

    [Fact]
    public async Task ObtenerResumenAsync_ConTipoQueryYGraphQLLanzaHttpRequestException_DeberiaLanzarErrorOperacionException()
    {
        _mockGraphQLCliente
            .Setup(g => g.EjecutarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, object?>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Fallo de red"));
        _mockConstruirVariables
            .Setup(c => c.ConstruirVariables(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .Returns(new Dictionary<string, object?>());

        var httpClient = new HttpClient(new MockHttpMessageHandler(HttpStatusCode.OK, "[]"));
        var cliente = new ResumenIncentivosFunctionCliente(
            httpClient,
            _mockGraphQLCliente.Object,
            _mockConstruirVariables.Object,
            _mockOpciones.Object,
            _mockConfiguration.Object,
            _mockKeyVault.Object,
            _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            cliente.ObtenerResumenAsync(
                "api/graphql",
                new Dictionary<string, object?>(),
                "",
                "query V { ventasResumen { anio } }",
                "query",
                CancellationToken.None));

        Assert.IsType<HttpRequestException>(ex.InnerException);
        Assert.Contains("resumen de incentivos", ex.Message);
    }

    [Fact]
    public async Task ObtenerResumenAsync_ConTipoPostYRespuestaArrayDeVariosElementos_DeberiaDevolverTodosLosElementos()
    {
        var jsonArray = """[{"id":1,"nombre":"A"},{"id":2,"nombre":"B"},{"id":3,"nombre":"C"}]""";
        var handler = new MockHttpMessageHandler(HttpStatusCode.OK, jsonArray);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") };
        var cliente = CrearCliente(httpClient);

        var resultado = await cliente.ObtenerResumenAsync(
            "api/resumen",
            new Dictionary<string, object?>(),
            null,
            null,
            "post",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(3, resultado.Count);
        Assert.Equal(1m, resultado[0]["id"]);
        Assert.Equal("A", resultado[0]["nombre"]);
        Assert.Equal(2m, resultado[1]["id"]);
        Assert.Equal("B", resultado[1]["nombre"]);
        Assert.Equal(3m, resultado[2]["id"]);
        Assert.Equal("C", resultado[2]["nombre"]);
    }
}
