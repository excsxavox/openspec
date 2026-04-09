using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerCustomerServiceCustomerSupportCasoDeUso"/>.
/// </summary>
public class ObtenerCustomerServiceCustomerSupportCasoDeUsoPruebasUnitarias
{
    private static readonly string BaseUrl = "https://api.ejemplo.com/";

    private readonly Mock<IClienteHttpExterno> _clienteHttpMock;
    private readonly Mock<IAffinityClientePort> _affinityClienteMock;
    private readonly IOptions<CustomerSupportClienteOptions> _opciones;

    public ObtenerCustomerServiceCustomerSupportCasoDeUsoPruebasUnitarias()
    {
        _clienteHttpMock = new Mock<IClienteHttpExterno>();
        _affinityClienteMock = new Mock<IAffinityClientePort>();
        _opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl });
    }

    private static ObtenerCustomerServiceCustomerSupportCasoDeUso CrearSut(
        IClienteHttpExterno? cliente = null,
        IOptions<CustomerSupportClienteOptions>? opciones = null,
        IAffinityClientePort? affinity = null)
    {
        return new ObtenerCustomerServiceCustomerSupportCasoDeUso(
            cliente ?? Mock.Of<IClienteHttpExterno>(),
            opciones ?? Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl }),
            affinity ?? Mock.Of<IAffinityClientePort>());
    }

    [Fact]
    public void Constructor_ConClienteNull_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCustomerServiceCustomerSupportCasoDeUso(
                null!,
                _opciones,
                _affinityClienteMock.Object));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EjecutarAsync_ClientIdVacio_DevuelveListaVaciaSinLlamarServicios(string? clientId)
    {
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync(clientId!);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _affinityClienteMock.Verify(x => x.AutenticarAsync(It.IsAny<CancellationToken>()), Times.Never);
        _clienteHttpMock.Verify(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_BaseUrlVacia_LanzaInvalidOperationException()
    {
        var opcionesVacias = Options.Create(new CustomerSupportClienteOptions { BaseUrl = "" });
        var sut = CrearSut(_clienteHttpMock.Object, opcionesVacias, _affinityClienteMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync("cliente-1"));
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta404_DevuelveListaVacia()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta { CodigoEstado = 404, Contenido = Array.Empty<byte>() });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.Empty(resultado);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(500)]
    public async Task EjecutarAsync_CodigoEstadoFueraDe2xx_DevuelveListaVacia(int codigoEstado)
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = codigoEstado,
                Contenido = Encoding.UTF8.GetBytes("{}")
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync("x");

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta200ConStatusFalse_DevuelveListaVacia()
    {
        var json = JsonSerializer.Serialize(new { status = false, message = "error" });
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(json)
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync("c1");

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta200ConStatusTrueYData_DevuelveRegistros()
    {
        const string json = """
            {"status":true,"data":[{"titule":"Gestión","company_id":1,"company_name":"C","plan_id":2,"plan_name":"P","entry_date":"2026-01-01","observation":"O","operator":"Op"}]}
            """;
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(json)
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync("241134");

        Assert.Single(resultado);
        Assert.Equal("Gestión", resultado[0].Title);
        Assert.Equal("Op", resultado[0].Operator);
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta200ConWrapperNulo_DevuelveListaVacia()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes("null")
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync("c");

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_JsonInvalido_LanzaInvalidOperationException()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes("{{{")
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync("c"));

        Assert.Contains("deserializar", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.IsType<JsonException>(ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ClientIdValido_UrlIncluyeQueryEscapada()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("t");
        LlamadaExternaRequest? capturada = null;
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .Callback<LlamadaExternaRequest, CancellationToken>((req, _) => capturada = req)
            .ReturnsAsync(new LlamadaExternaRespuesta { CodigoEstado = 200, Contenido = Encoding.UTF8.GetBytes("""{"status":true,"data":[]}""") });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        await sut.EjecutarAsync("id con espacio");

        Assert.NotNull(capturada);
        var pedido = capturada!;
        Assert.Equal("GET", pedido.Metodo);
        Assert.Contains("CustomerSupport/customerService", pedido.Url, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("client_id=" + Uri.EscapeDataString("id con espacio"), pedido.Url, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EjecutarAsync_ClienteHttpLanzaExcepcion_LanzaInvalidOperationException()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Timeout"));
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync("cliente-1"));
    }
}
