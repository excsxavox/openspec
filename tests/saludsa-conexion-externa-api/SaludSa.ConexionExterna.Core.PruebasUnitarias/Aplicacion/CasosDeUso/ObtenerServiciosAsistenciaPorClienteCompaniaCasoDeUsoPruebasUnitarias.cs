using System.Text;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso"/>.
/// </summary>
public class ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUsoPruebasUnitarias
{
    private static readonly string BaseUrl = "https://api.ejemplo.com/api/";

    private readonly Mock<IClienteHttpExterno> _clienteHttpMock;
    private readonly Mock<IAffinityClientePort> _affinityClienteMock;
    private readonly IOptions<CustomerSupportClienteOptions> _opciones;

    public ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUsoPruebasUnitarias()
    {
        _clienteHttpMock = new Mock<IClienteHttpExterno>();
        _affinityClienteMock = new Mock<IAffinityClientePort>();
        _opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl });
    }

    private static ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso CrearSut(
        IClienteHttpExterno? cliente = null,
        IOptions<CustomerSupportClienteOptions>? opciones = null,
        IAffinityClientePort? affinity = null)
    {
        return new ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso(
            cliente ?? Mock.Of<IClienteHttpExterno>(),
            opciones ?? Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl }),
            affinity ?? Mock.Of<IAffinityClientePort>());
    }

    [Fact]
    public void Constructor_ConClienteNull_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso(
                null!,
                _opciones,
                _affinityClienteMock.Object));
    }

    [Theory]
    [InlineData(null, "1")]
    [InlineData("", "1")]
    [InlineData("   ", "1")]
    [InlineData("id", null)]
    [InlineData("id", "")]
    [InlineData("id", "   ")]
    public async Task EjecutarAsync_IdentificacionOCompaniaInvalidos_NoLlamaServiciosExternos(
        string? clientIdentification,
        string? assistanceCompanyId)
    {
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync((clientIdentification!, assistanceCompanyId!));

        Assert.False(resultado.Exito);
        Assert.Contains("requeridos", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
        _affinityClienteMock.Verify(x => x.AutenticarAsync(It.IsAny<CancellationToken>()), Times.Never);
        _clienteHttpMock.Verify(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_BaseUrlVacia_LanzaInvalidOperationException()
    {
        var opcionesVacias = Options.Create(new CustomerSupportClienteOptions { BaseUrl = "" });
        var sut = CrearSut(_clienteHttpMock.Object, opcionesVacias, _affinityClienteMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.EjecutarAsync(("1712345678", "4")));
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta2xx_RetornaExitoYContenido()
    {
        const string cuerpo = "[{\"id\":1}]";
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("tok");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(cuerpo)
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync(("1712345678", "9"));

        Assert.True(resultado.Exito);
        Assert.Equal(cuerpo, resultado.Contenido);
    }

    [Fact]
    public async Task EjecutarAsync_RespuestaNo2xx_RetornaFalloConCodigoEnMensaje()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("tok");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 500,
                Contenido = Encoding.UTF8.GetBytes("err")
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync(("a", "b"));

        Assert.False(resultado.Exito);
        Assert.Contains("500", resultado.Mensaje, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EjecutarAsync_SolicitudValida_UrlIncluyeQueryEscapada()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("t");
        LlamadaExternaRequest? capturada = null;
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .Callback<LlamadaExternaRequest, CancellationToken>((req, _) => capturada = req)
            .ReturnsAsync(new LlamadaExternaRespuesta { CodigoEstado = 200, Contenido = Array.Empty<byte>() });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        await sut.EjecutarAsync(("17/03", "a&b"));

        Assert.NotNull(capturada);
        var pedido = capturada!;
        Assert.Equal("GET", pedido.Metodo);
        Assert.Contains("getAssistanceServicesByClientCompany", pedido.Url, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(Uri.EscapeDataString("17/03"), pedido.Url, StringComparison.Ordinal);
        Assert.Contains(Uri.EscapeDataString("a&b"), pedido.Url, StringComparison.Ordinal);
        Assert.NotNull(pedido.Encabezados);
        Assert.Equal("Bearer t", pedido.Encabezados["Authorization"]);
        Assert.Equal("text/plain", pedido.Encabezados["Accept"]);
    }

    [Fact]
    public async Task EjecutarAsync_ClienteHttpLanzaExcepcion_LanzaInvalidOperationException()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("t");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("timeout"));
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(("1", "2")));

        Assert.Contains("inesperado", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(ex.InnerException);
    }
}
