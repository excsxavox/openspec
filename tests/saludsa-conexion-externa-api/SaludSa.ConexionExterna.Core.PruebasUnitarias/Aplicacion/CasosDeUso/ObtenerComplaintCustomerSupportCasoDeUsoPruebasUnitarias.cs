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
/// Pruebas unitarias para <see cref="ObtenerComplaintCustomerSupportCasoDeUso"/>.
/// </summary>
public class ObtenerComplaintCustomerSupportCasoDeUsoPruebasUnitarias
{
    private static readonly string BaseUrl = "https://api.ejemplo.com/api/";

    private readonly Mock<IClienteHttpExterno> _clienteHttpMock;
    private readonly Mock<IAffinityClientePort> _affinityClienteMock;
    private readonly IOptions<CustomerSupportClienteOptions> _opciones;

    public ObtenerComplaintCustomerSupportCasoDeUsoPruebasUnitarias()
    {
        _clienteHttpMock = new Mock<IClienteHttpExterno>();
        _affinityClienteMock = new Mock<IAffinityClientePort>();
        _opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl });
    }

    private static ObtenerComplaintCustomerSupportCasoDeUso CrearSut(
        IClienteHttpExterno? cliente = null,
        IOptions<CustomerSupportClienteOptions>? opciones = null,
        IAffinityClientePort? affinity = null)
    {
        return new ObtenerComplaintCustomerSupportCasoDeUso(
            cliente ?? Mock.Of<IClienteHttpExterno>(),
            opciones ?? Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl }),
            affinity ?? Mock.Of<IAffinityClientePort>());
    }

    [Fact]
    public void Constructor_ConClienteNull_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ObtenerComplaintCustomerSupportCasoDeUso(
                null!,
                _opciones,
                _affinityClienteMock.Object));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EjecutarAsync_IdVacio_NoLlamaServiciosExternos(string? id)
    {
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync(id!);

        Assert.False(resultado.Exito);
        Assert.Contains("requerido", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
        _affinityClienteMock.Verify(x => x.AutenticarAsync(It.IsAny<CancellationToken>()), Times.Never);
        _clienteHttpMock.Verify(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_BaseUrlVacia_LanzaInvalidOperationException()
    {
        var opcionesVacias = Options.Create(new CustomerSupportClienteOptions { BaseUrl = "" });
        var sut = CrearSut(_clienteHttpMock.Object, opcionesVacias, _affinityClienteMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync("1045014"));
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta2xx_RetornaExitoYContenido()
    {
        const string cuerpo = "{\"ok\":true}";
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("tok");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(cuerpo)
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync("1045014");

        Assert.True(resultado.Exito);
        Assert.Equal(cuerpo, resultado.Contenido);
        Assert.Contains("exitosamente", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_RespuestaNo2xx_RetornaFalloConCodigoEnMensaje()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("tok");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 404,
                Contenido = Encoding.UTF8.GetBytes("no encontrado")
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync("999");

        Assert.False(resultado.Exito);
        Assert.Contains("404", resultado.Mensaje, StringComparison.Ordinal);
        Assert.Equal("no encontrado", resultado.Contenido);
    }

    [Fact]
    public async Task EjecutarAsync_IdConCaracteresEspeciales_UrlEscapaSegmento()
    {
        const string id = "10 5";
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("t");
        LlamadaExternaRequest? capturada = null;
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .Callback<LlamadaExternaRequest, CancellationToken>((req, _) => capturada = req)
            .ReturnsAsync(new LlamadaExternaRespuesta { CodigoEstado = 200, Contenido = Array.Empty<byte>() });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        await sut.EjecutarAsync(id);

        Assert.NotNull(capturada);
        var pedido = capturada!;
        Assert.Contains("CustomerSupport/complaint/" + Uri.EscapeDataString(id), pedido.Url, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("GET", pedido.Metodo);
    }

    [Fact]
    public async Task EjecutarAsync_ClienteHttpLanzaExcepcion_LanzaInvalidOperationException()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("t");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("error"));
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync("1"));

        Assert.Contains("inesperado", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(ex.InnerException);
    }
}
