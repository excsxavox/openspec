using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerNombreArchivoDigitalizacionCasoDeUso"/>.
/// </summary>
public class ObtenerNombreArchivoDigitalizacionCasoDeUsoPruebasUnitarias
{
    private const string UrlBasePruebas = "https://api-digitalizacion.test/";

    private readonly Mock<IClienteHttpExterno> _mockClienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly Mock<IAffinityClientePort> _mockAffinityCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerNombreArchivoDigitalizacionCasoDeUso _casoDeUso;

    public ObtenerNombreArchivoDigitalizacionCasoDeUsoPruebasUnitarias()
    {
        _mockClienteHttpExterno = new Mock<IClienteHttpExterno>();
        _opcionesCustomerSupport = Options.Create(new CustomerSupportClienteOptions { BaseUrl = UrlBasePruebas });
        _mockAffinityCliente = new Mock<IAffinityClientePort>();
        _mockLogger = new Mock<ILoggerPort>();

        _casoDeUso = new ObtenerNombreArchivoDigitalizacionCasoDeUso(
            _mockClienteHttpExterno.Object,
            _opcionesCustomerSupport,
            _mockAffinityCliente.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConClienteHttpExternoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombreArchivoDigitalizacionCasoDeUso(
                null!,
                _opcionesCustomerSupport,
                _mockAffinityCliente.Object,
                _mockLogger.Object));

        Assert.Equal("clienteHttpExterno", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesCustomerSupportNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombreArchivoDigitalizacionCasoDeUso(
                _mockClienteHttpExterno.Object,
                null!,
                _mockAffinityCliente.Object,
                _mockLogger.Object));

        Assert.Equal("opcionesCustomerSupport", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConAffinityClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombreArchivoDigitalizacionCasoDeUso(
                _mockClienteHttpExterno.Object,
                _opcionesCustomerSupport,
                null!,
                _mockLogger.Object));

        Assert.Equal("affinityCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombreArchivoDigitalizacionCasoDeUso(
                _mockClienteHttpExterno.Object,
                _opcionesCustomerSupport,
                _mockAffinityCliente.Object,
                null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlVacio_DeberiaLanzarInvalidOperationException()
    {
        var opcionesVacio = Options.Create(new CustomerSupportClienteOptions { BaseUrl = "" });
        var casoDeUso = new ObtenerNombreArchivoDigitalizacionCasoDeUso(
            _mockClienteHttpExterno.Object,
            opcionesVacio,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.EjecutarAsync(2245523));

        Assert.Contains("BaseUrl no está configurado", ex.Message);
        Assert.Contains("CustomerSupport--BaseUrl", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlNull_DeberiaLanzarInvalidOperationException()
    {
        var opcionesNull = Options.Create(new CustomerSupportClienteOptions { BaseUrl = null! });
        var casoDeUso = new ObtenerNombreArchivoDigitalizacionCasoDeUso(
            _mockClienteHttpExterno.Object,
            opcionesNull,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.EjecutarAsync(2245523));

        Assert.Contains("BaseUrl no está configurado", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaExitosa_DeberiaRetornarResultadoConContenido()
    {
        const int contractId = 2245523;
        const string tokenEsperado = "token-bearer-pruebas";
        var contenidoRespuesta = System.Text.Encoding.UTF8.GetBytes("contrato_2245523.pdf");

        _mockAffinityCliente
            .Setup(c => c.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(tokenEsperado);

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                TipoContenido = "text/plain",
                Contenido = contenidoRespuesta
            });

        var resultado = await _casoDeUso.EjecutarAsync(contractId);

        Assert.NotNull(resultado);
        Assert.Equal(200, resultado.CodigoEstado);
        Assert.Equal("text/plain", resultado.TipoContenido);
        Assert.Equal(contenidoRespuesta, resultado.Contenido);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r =>
                    r.Url.Contains("api/digitalization/getFileName") &&
                    r.Url.Contains("contract_id=2245523") &&
                    r.Metodo == "GET" &&
                    r.Encabezados != null &&
                    r.Encabezados.ContainsKey("Authorization") &&
                    r.Encabezados["Authorization"] == $"Bearer {tokenEsperado}" &&
                    r.Encabezados.ContainsKey("accept") &&
                    r.Encabezados["accept"] == "text/plain"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_VerificaUrlIncluyeContractId()
    {
        const int contractId = 12345;
        _mockAffinityCliente
            .Setup(c => c.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync("token");

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                TipoContenido = "text/plain",
                Contenido = Array.Empty<byte>()
            });

        await _casoDeUso.EjecutarAsync(contractId);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r =>
                    r.Url.Contains("contract_id=12345") &&
                    r.Url.StartsWith(UrlBasePruebas, StringComparison.Ordinal)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConErrorDeAutenticacion_DeberiaLanzarInvalidOperationException()
    {
        const int contractId = 2245523;
        _mockAffinityCliente
            .Setup(c => c.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Token inválido"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(contractId));

        Assert.Contains("Error al obtener el nombre de archivo de digitalización", ex.Message);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al obtener nombre de archivo de digitalización")),
                It.IsAny<Exception>()),
            Times.Once);
        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConErrorEnClienteHttp_DeberiaLanzarInvalidOperationException()
    {
        const int contractId = 2245523;
        _mockAffinityCliente
            .Setup(c => c.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync("token");

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(contractId));

        Assert.Contains("Error al obtener el nombre de archivo de digitalización", ex.Message);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al obtener nombre de archivo de digitalización")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlSinBarraFinal_DeberiaConcatenarRutaCorrectamente()
    {
        var opcionesSinBarra = Options.Create(new CustomerSupportClienteOptions { BaseUrl = "https://host.test" });
        var casoDeUso = new ObtenerNombreArchivoDigitalizacionCasoDeUso(
            _mockClienteHttpExterno.Object,
            opcionesSinBarra,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        _mockAffinityCliente
            .Setup(c => c.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync("token");

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                TipoContenido = "text/plain",
                Contenido = Array.Empty<byte>()
            });

        await casoDeUso.EjecutarAsync(1);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r =>
                    r.Url == "https://host.test/api/digitalization/getFileName?contract_id=1"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
