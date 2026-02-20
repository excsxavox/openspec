using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerCancelacionesCustomerSupportCasoDeUso"/>.
/// </summary>
public class ObtenerCancelacionesCustomerSupportCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteHttpExterno> _mockClienteHttpExterno;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<IAffinityClientePort> _mockAffinityCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerCancelacionesCustomerSupportCasoDeUso _casoDeUso;

    public ObtenerCancelacionesCustomerSupportCasoDeUsoPruebasUnitarias()
    {
        _mockClienteHttpExterno = new Mock<IClienteHttpExterno>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockAffinityCliente = new Mock<IAffinityClientePort>();
        _mockLogger = new Mock<ILoggerPort>();

        _casoDeUso = new ObtenerCancelacionesCustomerSupportCasoDeUso(
            _mockClienteHttpExterno.Object,
            _mockConfiguration.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConClienteHttpExternoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCancelacionesCustomerSupportCasoDeUso(
                null!,
                _mockConfiguration.Object,
                _mockAffinityCliente.Object,
                _mockLogger.Object));

        Assert.Equal("clienteHttpExterno", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCancelacionesCustomerSupportCasoDeUso(
                _mockClienteHttpExterno.Object,
                null!,
                _mockAffinityCliente.Object,
                _mockLogger.Object));

        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConAffinityClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCancelacionesCustomerSupportCasoDeUso(
                _mockClienteHttpExterno.Object,
                _mockConfiguration.Object,
                null!,
                _mockLogger.Object));

        Assert.Equal("affinityCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerCancelacionesCustomerSupportCasoDeUso(
                _mockClienteHttpExterno.Object,
                _mockConfiguration.Object,
                _mockAffinityCliente.Object,
                null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConClientIdVacio_DeberiaRetornarListaVacia()
    {
        var resultado = await _casoDeUso.EjecutarAsync("");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("client_id vacío")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConClientIdNull_DeberiaRetornarListaVacia()
    {
        var resultado = await _casoDeUso.EjecutarAsync(null!);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConErrorDeAutenticacion_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarUrlBase();
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de autenticación"));

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al autenticar con Affinity")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarListaDeCancelaciones()
    {
        const string clientId = "1306824515";
        const string token = "token-test-123";
        ConfigurarUrlBase();
        ConfigurarTokenAffinity(token);

        var cancelacionesEsperadas = new List<CancelacionCustomerSupportDto>
        {
            new()
            {
                Title = "Cancelación de plan",
                CompanyId = 1,
                PlanId = 100,
                CompanyName = "Compañía Test",
                PlanName = "Plan Básico",
                EventDate = "2026-02-20T21:26:13.340Z",
                Reason = "Solicitud del cliente",
                User = "usuario@test.com"
            },
            new()
            {
                Title = "Cancelación de plan 2",
                CompanyId = 2,
                PlanId = 200,
                CompanyName = "Compañía Test 2",
                PlanName = "Plan Premium",
                EventDate = "2026-02-19T10:00:00.000Z",
                Reason = "Cambio de plan",
                User = "usuario2@test.com"
            }
        };

        var respuestaWrapper = new CancelacionesCustomerSupportRespuesta
        {
            Status = true,
            Data = cancelacionesEsperadas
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
                    r.Url.Contains("api/CustomerSupport/cancellation") &&
                    r.Url.Contains($"client_id={clientId}") &&
                    r.Metodo == "GET" &&
                    r.Encabezados != null &&
                    r.Encabezados.ContainsKey("Authorization") &&
                    r.Encabezados["Authorization"] == $"Bearer {token}"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        Assert.Equal(cancelacionesEsperadas[0].Title, resultado[0].Title);
        Assert.Equal(cancelacionesEsperadas[0].CompanyId, resultado[0].CompanyId);
        Assert.Equal(cancelacionesEsperadas[0].PlanId, resultado[0].PlanId);
        Assert.Equal(cancelacionesEsperadas[1].Title, resultado[1].Title);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCode404_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarUrlBase();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 404,
            Contenido = Array.Empty<byte>()
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("No se encontraron cancelaciones")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCode500_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarUrlBase();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 500,
            Contenido = Encoding.UTF8.GetBytes("Error interno del servidor")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Error al consultar cancelaciones desde CustomerSupport")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusFalse_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarUrlBase();
        ConfigurarTokenAffinity();

        var respuestaWrapper = new CancelacionesCustomerSupportRespuesta
        {
            Status = false,
            Message = "Error en la consulta",
            Error = new ErrorCustomerSupportDto
            {
                Code = 500,
                Title = "Error",
                Message = "Error específico",
                DebugMessage = "Detalles del error"
            }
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

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("CustomerSupport retornó status false")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaNull_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarUrlBase();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes("null")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Respuesta nula")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConDataNull_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarUrlBase();
        ConfigurarTokenAffinity();

        var respuestaWrapper = new CancelacionesCustomerSupportRespuesta
        {
            Status = true,
            Data = null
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

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConJsonInvalido_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarUrlBase();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes("{ json inválido }")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al deserializar respuesta")),
                It.IsAny<JsonException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelClienteHttp_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarUrlBase();
        ConfigurarTokenAffinity();

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error inesperado")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConUrlDesdeConfiguracion_DeberiaUsarUrlConfigurada()
    {
        const string clientId = "1306824515";
        const string urlConfigurada = "https://api-customersupport.test";
        _mockConfiguration
            .Setup(c => c["CustomerSupport:BaseUrl"])
            .Returns(urlConfigurada);
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new CancelacionesCustomerSupportRespuesta
            {
                Status = true,
                Data = new List<CancelacionCustomerSupportDto>()
            }))
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        await _casoDeUso.EjecutarAsync(clientId);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url.StartsWith($"{urlConfigurada}/api/CustomerSupport/cancellation")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConUrlPorDefecto_DeberiaUsarUrlPorDefecto()
    {
        const string clientId = "1306824515";
        const string urlPorDefecto = "https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007";
        _mockConfiguration
            .Setup(c => c["CustomerSupport:BaseUrl"])
            .Returns((string?)null);
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new CancelacionesCustomerSupportRespuesta
            {
                Status = true,
                Data = new List<CancelacionCustomerSupportDto>()
            }))
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        await _casoDeUso.EjecutarAsync(clientId);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url.StartsWith($"{urlPorDefecto}/api/CustomerSupport/cancellation")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConUrlSinBarraFinal_DeberiaAgregarBarra()
    {
        const string clientId = "1306824515";
        const string baseUrl = "https://api-customersupport.test";
        _mockConfiguration
            .Setup(c => c["CustomerSupport:BaseUrl"])
            .Returns(baseUrl);
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new CancelacionesCustomerSupportRespuesta
            {
                Status = true,
                Data = new List<CancelacionCustomerSupportDto>()
            }))
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        await _casoDeUso.EjecutarAsync(clientId);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url == $"{baseUrl}/api/CustomerSupport/cancellation?client_id={clientId}"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConClientIdConCaracteresEspeciales_DeberiaEscaparCorrectamente()
    {
        const string clientId = "1306824515&test=value";
        ConfigurarUrlBase();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new CancelacionesCustomerSupportRespuesta
            {
                Status = true,
                Data = new List<CancelacionCustomerSupportDto>()
            }))
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        await _casoDeUso.EjecutarAsync(clientId);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => 
                    r.Url.Contains("client_id=") &&
                    !r.Url.Contains(clientId)), // Debe estar escapado
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private void ConfigurarUrlBase(string baseUrl = "https://api-customersupport.test/")
    {
        _mockConfiguration
            .Setup(c => c["CustomerSupport:BaseUrl"])
            .Returns(baseUrl);
    }

    private void ConfigurarTokenAffinity(string token = "token-test-123")
    {
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
    }
}
