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
/// Pruebas unitarias para <see cref="CrearSolicitudAsistenciaCustomerSupportCasoDeUso"/>.
/// </summary>
public class CrearSolicitudAsistenciaCustomerSupportCasoDeUsoPruebasUnitarias
{
    private static readonly string BaseUrl = "https://api.ejemplo.com/api/";

    private readonly Mock<IClienteHttpExterno> _clienteHttpMock;
    private readonly Mock<IAffinityClientePort> _affinityClienteMock;
    private readonly IOptions<CustomerSupportClienteOptions> _opciones;

    public CrearSolicitudAsistenciaCustomerSupportCasoDeUsoPruebasUnitarias()
    {
        _clienteHttpMock = new Mock<IClienteHttpExterno>();
        _affinityClienteMock = new Mock<IAffinityClientePort>();
        _opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl });
    }

    private static CrearSolicitudAsistenciaCustomerSupportCasoDeUso CrearSut(
        IClienteHttpExterno? cliente = null,
        IOptions<CustomerSupportClienteOptions>? opciones = null,
        IAffinityClientePort? affinity = null)
    {
        return new CrearSolicitudAsistenciaCustomerSupportCasoDeUso(
            cliente ?? Mock.Of<IClienteHttpExterno>(),
            opciones ?? Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl }),
            affinity ?? Mock.Of<IAffinityClientePort>());
    }

    [Fact]
    public void Constructor_ConClienteNull_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CrearSolicitudAsistenciaCustomerSupportCasoDeUso(
                null!,
                _opciones,
                _affinityClienteMock.Object));
    }

    [Fact]
    public void Constructor_ConOpcionesNull_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CrearSolicitudAsistenciaCustomerSupportCasoDeUso(
                _clienteHttpMock.Object,
                null!,
                _affinityClienteMock.Object));
    }

    [Fact]
    public void Constructor_ConAffinityNull_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CrearSolicitudAsistenciaCustomerSupportCasoDeUso(
                _clienteHttpMock.Object,
                _opciones,
                null!));
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 0, 1)]
    [InlineData(1, 1, 0)]
    [InlineData(-1, 1, 1)]
    public async Task EjecutarAsync_ParametrosInvalidos_NoLlamaServiciosExternosYRetornaFallo(
        int contractId,
        int requestTypeId,
        int userId)
    {
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync((contractId, requestTypeId, userId));

        Assert.False(resultado.Exito);
        Assert.Contains("mayores a 0", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
        _affinityClienteMock.Verify(x => x.AutenticarAsync(It.IsAny<CancellationToken>()), Times.Never);
        _clienteHttpMock.Verify(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_BaseUrlVacia_LanzaInvalidOperationException()
    {
        var opcionesVacias = Options.Create(new CustomerSupportClienteOptions { BaseUrl = "" });
        var sut = CrearSut(_clienteHttpMock.Object, opcionesVacias, _affinityClienteMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.EjecutarAsync((1, 2, 3)));
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta2xx_RetornaExitoYContenido()
    {
        const string cuerpo = "{\"id\":99}";
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token-abc");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 201,
                Contenido = Encoding.UTF8.GetBytes(cuerpo)
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync((10, 20, 30));

        Assert.True(resultado.Exito);
        Assert.Equal(cuerpo, resultado.Contenido);
        Assert.Contains("exitosamente", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_RespuestaNo2xx_RetornaFalloConCodigoEnMensaje()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("t");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 422,
                Contenido = Encoding.UTF8.GetBytes("detalle")
            });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync((1, 1, 1));

        Assert.False(resultado.Exito);
        Assert.Contains("422", resultado.Mensaje, StringComparison.Ordinal);
        Assert.Equal("detalle", resultado.Contenido);
    }

    [Fact]
    public async Task EjecutarAsync_SolicitudValida_EnviaPostConCuerpoJsonYEncabezadosEsperados()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("mi-token");
        LlamadaExternaRequest? capturada = null;
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .Callback<LlamadaExternaRequest, CancellationToken>((req, _) => capturada = req)
            .ReturnsAsync(new LlamadaExternaRespuesta { CodigoEstado = 200, Contenido = Array.Empty<byte>() });
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        await sut.EjecutarAsync((5, 6, 7));

        Assert.NotNull(capturada);
        var pedido = capturada!;
        Assert.Equal("POST", pedido.Metodo);
        Assert.Contains("CustomerSupport/assistanceRequest", pedido.Url, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("application/json-patch+json", pedido.ContentType);
        Assert.NotNull(pedido.Encabezados);
        Assert.Equal("Bearer mi-token", pedido.Encabezados["Authorization"]);
        Assert.Equal("application/json-patch+json", pedido.Encabezados["Content-Type"]);
        using var doc = JsonDocument.Parse(pedido.Cuerpo ?? "{}");
        Assert.Equal(5, doc.RootElement.GetProperty("contract_id").GetInt32());
        Assert.Equal(6, doc.RootElement.GetProperty("request_type_id").GetInt32());
        Assert.Equal(7, doc.RootElement.GetProperty("user_id").GetInt32());
    }

    [Fact]
    public async Task EjecutarAsync_ClienteHttpLanzaExcepcion_LanzaInvalidOperationException()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("t");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("fallo red"));
        var sut = CrearSut(_clienteHttpMock.Object, _opciones, _affinityClienteMock.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync((1, 1, 1)));

        Assert.Contains("inesperado", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(ex.InnerException);
    }
}
