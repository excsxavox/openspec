using System.Text;
using System.Text.Json;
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
/// Pruebas unitarias para <see cref="ObtenerPagosInstalmentosAffinityCasoDeUso"/>.
/// </summary>
public class ObtenerPagosInstalmentosAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteHttpExterno> _mockClienteHttpExterno;
    private readonly Mock<IOptions<AffinityClienteOptions>> _mockOpcionesAffinity;
    private readonly Mock<IAffinityClientePort> _mockAffinityCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerPagosInstalmentosAffinityCasoDeUso _casoDeUso;

    public ObtenerPagosInstalmentosAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockClienteHttpExterno = new Mock<IClienteHttpExterno>();
        _mockOpcionesAffinity = new Mock<IOptions<AffinityClienteOptions>>();
        _mockAffinityCliente = new Mock<IAffinityClientePort>();
        _mockLogger = new Mock<ILoggerPort>();

        _casoDeUso = new ObtenerPagosInstalmentosAffinityCasoDeUso(
            _mockClienteHttpExterno.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConClienteHttpExternoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPagosInstalmentosAffinityCasoDeUso(
                null!,
                _mockOpcionesAffinity.Object,
                _mockAffinityCliente.Object,
                _mockLogger.Object));

        Assert.Equal("clienteHttpExterno", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesAffinityNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPagosInstalmentosAffinityCasoDeUso(
                _mockClienteHttpExterno.Object,
                null!,
                _mockAffinityCliente.Object,
                _mockLogger.Object));

        Assert.Equal("opcionesAffinity", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConAffinityClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPagosInstalmentosAffinityCasoDeUso(
                _mockClienteHttpExterno.Object,
                _mockOpcionesAffinity.Object,
                null!,
                _mockLogger.Object));

        Assert.Equal("affinityCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPagosInstalmentosAffinityCasoDeUso(
                _mockClienteHttpExterno.Object,
                _mockOpcionesAffinity.Object,
                _mockAffinityCliente.Object,
                null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdContratoVacio_DeberiaRetornarNull()
    {
        ConfigurarOpcionesAffinity();

        var resultado = await _casoDeUso.EjecutarAsync("");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("ID de contrato vacío")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdContratoNull_DeberiaRetornarNull()
    {
        ConfigurarOpcionesAffinity();

        var resultado = await _casoDeUso.EjecutarAsync(null!);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConErrorDeAutenticacion_DeberiaRetornarNull()
    {
        const string idContrato = "CONTRACT-123";
        ConfigurarOpcionesAffinity();
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de autenticación"));

        var resultado = await _casoDeUso.EjecutarAsync(idContrato);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al autenticar con Affinity")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlVacia_DeberiaRetornarNullYLoguearError()
    {
        const string idContrato = "CONTRACT-123";
        var opciones = new AffinityClienteOptions { BaseUrl = "" };
        _mockOpcionesAffinity.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();

        var resultado = await _casoDeUso.EjecutarAsync(idContrato);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error inesperado")),
                It.Is<InvalidOperationException>(ex => ex.Message.Contains("BaseUrl no está configurado")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarPagosInstalmentos()
    {
        const string idContrato = "CONTRACT-123";
        const string token = "token-test-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity(token);

        var pagosEsperados = new PagosInstalmentosAffinityDto
        {
            Total = 1000.00m,
            TotalPaid = 500.00m,
            TotalCreditNote = 0m,
            Installments = new List<InstalmentoAffinityDto>
            {
                new()
                {
                    PaymentInstallmentId = 1,
                    ContractId = 123,
                    PaymentInstallmentNumber = 1,
                    DateToPay = "2024-01-01",
                    CreatedDate = "2023-12-01",
                    DatePaid = "2024-01-01",
                    InstallmentAmount = 500.00m,
                    InstallmentStatusName = "Pagado"
                }
            }
        };

        var respuestaWrapper = new PagosInstalmentosAffinityRespuesta
        {
            Status = true,
            Data = pagosEsperados
        };

        var respuestaJson = JsonSerializer.Serialize(respuestaWrapper);
        var respuestaBytes = Encoding.UTF8.GetBytes(respuestaJson);

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = respuestaBytes,
            TipoContenido = "application/json"
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r =>
                    r.Url.Contains("api/sales/PaymentInstallments") &&
                    r.Url.Contains(idContrato) &&
                    r.Metodo == "GET" &&
                    r.Encabezados != null &&
                    r.Encabezados.ContainsKey("Authorization") &&
                    r.Encabezados["Authorization"] == $"Bearer {token}"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(idContrato);

        Assert.NotNull(resultado);
        Assert.Equal(pagosEsperados.Total, resultado.Total);
        Assert.Equal(pagosEsperados.TotalPaid, resultado.TotalPaid);
        Assert.Single(resultado.Installments);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCode404_DeberiaRetornarNull()
    {
        const string idContrato = "CONTRACT-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 404,
            Contenido = Array.Empty<byte>()
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(idContrato);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("No se encontraron pagos")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCode500_DeberiaRetornarNull()
    {
        const string idContrato = "CONTRACT-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 500,
            Contenido = Encoding.UTF8.GetBytes("Error interno")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(idContrato);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Error al consultar pagos desde Affinity")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusFalse_DeberiaRetornarNull()
    {
        const string idContrato = "CONTRACT-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaWrapper = new PagosInstalmentosAffinityRespuesta
        {
            Status = false,
            Message = "Error en la consulta",
            Error = new ErrorInfoDto { Message = "Error específico" }
        };

        var respuestaJson = JsonSerializer.Serialize(respuestaWrapper);
        var respuestaBytes = Encoding.UTF8.GetBytes(respuestaJson);

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = respuestaBytes,
            TipoContenido = "application/json"
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(idContrato);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Affinity retornó status false")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaNull_DeberiaRetornarNull()
    {
        const string idContrato = "CONTRACT-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes("null")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(idContrato);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConJsonInvalido_DeberiaRetornarNull()
    {
        const string idContrato = "CONTRACT-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes("{ json inválido }")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(idContrato);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al deserializar respuesta")),
                It.IsAny<JsonException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelClienteHttp_DeberiaRetornarNull()
    {
        const string idContrato = "CONTRACT-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await _casoDeUso.EjecutarAsync(idContrato);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error inesperado")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlSinBarraFinal_DeberiaAgregarBarra()
    {
        const string idContrato = "CONTRACT-123";
        const string baseUrl = "https://api-affinity.test";
        var opciones = new AffinityClienteOptions { BaseUrl = baseUrl };
        _mockOpcionesAffinity.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new PagosInstalmentosAffinityRespuesta
            {
                Status = true,
                Data = new PagosInstalmentosAffinityDto()
            }))
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        await _casoDeUso.EjecutarAsync(idContrato);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url == $"{baseUrl}/api/sales/PaymentInstallments/{idContrato}"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private void ConfigurarOpcionesAffinity(string baseUrl = "https://api-affinity.test/")
    {
        var opciones = new AffinityClienteOptions { BaseUrl = baseUrl };
        _mockOpcionesAffinity.Setup(o => o.Value).Returns(opciones);
    }

    private void ConfigurarTokenAffinity(string token = "token-test-123")
    {
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
    }
}
