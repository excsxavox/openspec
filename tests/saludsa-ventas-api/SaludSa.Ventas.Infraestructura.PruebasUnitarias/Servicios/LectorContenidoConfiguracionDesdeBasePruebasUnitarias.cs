using System.Net;
using System.Net.Http;
using Grpc.Core;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.KeyVault;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="LectorContenidoConfiguracionDesdeBase"/>.
/// </summary>
public class LectorContenidoConfiguracionDesdeBasePruebasUnitarias
{
    private static (Mock<MenuGrpc.MenuGrpcClient> MockMenu, Mock<IObtenerIdCompaniaUsuarioPort> MockCompania,
        Mock<IHttpClientFactory> MockHttp, Mock<IServicioKeyVault> MockKeyVault) CrearMocks()
    {
        var callInvoker = new Mock<CallInvoker>();
        var mockMenu = new Mock<MenuGrpc.MenuGrpcClient>(callInvoker.Object);
        var mockCompania = new Mock<IObtenerIdCompaniaUsuarioPort>();
        var mockHttp = new Mock<IHttpClientFactory>();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        return (mockMenu, mockCompania, mockHttp, mockKeyVault);
    }

    private static IOptions<ConfiguracionNuevaVentaBlobOpciones> CrearOpciones(
        string? codigoComponente = "nueva-venta",
        string nombreSecreto = "TestConnectionString")
    {
        return Options.Create(new ConfiguracionNuevaVentaBlobOpciones
        {
            CodigoComponenteNuevaVenta = codigoComponente,
            NombreSecretoConnectionString = nombreSecreto
        });
    }

    [Fact]
    public void Constructor_ConMenuClientNull_DeberiaLanzarArgumentNullException()
    {
        var (_, mockCompania, mockHttp, mockKeyVault) = CrearMocks();
        var opciones = CrearOpciones();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LectorContenidoConfiguracionDesdeBase(
                null!,
                opciones,
                mockCompania.Object,
                mockHttp.Object,
                mockKeyVault.Object));

        Assert.Equal("menuClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesNull_DeberiaLanzarArgumentNullException()
    {
        var (mockMenu, mockCompania, mockHttp, mockKeyVault) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LectorContenidoConfiguracionDesdeBase(
                mockMenu.Object,
                null!,
                mockCompania.Object,
                mockHttp.Object,
                mockKeyVault.Object));

        Assert.Equal("opciones", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerIdCompaniaNull_DeberiaLanzarArgumentNullException()
    {
        var (mockMenu, _, mockHttp, mockKeyVault) = CrearMocks();
        var opciones = CrearOpciones();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LectorContenidoConfiguracionDesdeBase(
                mockMenu.Object,
                opciones,
                null!,
                mockHttp.Object,
                mockKeyVault.Object));

        Assert.Equal("obtenerIdCompaniaUsuario", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConHttpClientFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var (mockMenu, mockCompania, _, mockKeyVault) = CrearMocks();
        var opciones = CrearOpciones();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LectorContenidoConfiguracionDesdeBase(
                mockMenu.Object,
                opciones,
                mockCompania.Object,
                null!,
                mockKeyVault.Object));

        Assert.Equal("httpClientFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioKeyVaultNull_DeberiaLanzarArgumentNullException()
    {
        var (mockMenu, mockCompania, mockHttp, _) = CrearMocks();
        var opciones = CrearOpciones();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LectorContenidoConfiguracionDesdeBase(
                mockMenu.Object,
                opciones,
                mockCompania.Object,
                mockHttp.Object,
                null!));

        Assert.Equal("servicioKeyVault", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerContenidoAsync_ConRutaRelativaVacia_DeberiaLanzarArgumentException()
    {
        var (mockMenu, mockCompania, mockHttp, mockKeyVault) = CrearMocks();
        var sut = new LectorContenidoConfiguracionDesdeBase(
            mockMenu.Object,
            CrearOpciones(),
            mockCompania.Object,
            mockHttp.Object,
            mockKeyVault.Object);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.ObtenerContenidoAsync("   "));

        Assert.Equal("rutaRelativa", ex.ParamName);
    }

    private sealed class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly string _content;

        public MockHttpMessageHandler(string content) => _content = content;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_content)
            });
        }
    }
}
