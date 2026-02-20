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
/// Pruebas unitarias para <see cref="ObtenerDependientesAffinityCasoDeUso"/>.
/// </summary>
public class ObtenerDependientesAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteHttpExterno> _mockClienteHttpExterno;
    private readonly Mock<IOptions<AffinityClienteOptions>> _mockOpcionesAffinity;
    private readonly Mock<IAffinityClientePort> _mockAffinityCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerDependientesAffinityCasoDeUso _casoDeUso;

    public ObtenerDependientesAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockClienteHttpExterno = new Mock<IClienteHttpExterno>();
        _mockOpcionesAffinity = new Mock<IOptions<AffinityClienteOptions>>();
        _mockAffinityCliente = new Mock<IAffinityClientePort>();
        _mockLogger = new Mock<ILoggerPort>();

        _casoDeUso = new ObtenerDependientesAffinityCasoDeUso(
            _mockClienteHttpExterno.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConClienteHttpExternoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDependientesAffinityCasoDeUso(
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
            new ObtenerDependientesAffinityCasoDeUso(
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
            new ObtenerDependientesAffinityCasoDeUso(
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
            new ObtenerDependientesAffinityCasoDeUso(
                _mockClienteHttpExterno.Object,
                _mockOpcionesAffinity.Object,
                _mockAffinityCliente.Object,
                null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroCertificadoVacio_DeberiaRetornarListaVacia()
    {
        ConfigurarOpcionesAffinity();

        var resultado = await _casoDeUso.EjecutarAsync("");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("número de certificado vacío")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroCertificadoNull_DeberiaRetornarListaVacia()
    {
        ConfigurarOpcionesAffinity();

        var resultado = await _casoDeUso.EjecutarAsync(null!);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConErrorDeAutenticacion_DeberiaRetornarListaVacia()
    {
        const string numeroCertificado = "CERT-123";
        ConfigurarOpcionesAffinity();
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de autenticación"));

        var resultado = await _casoDeUso.EjecutarAsync(numeroCertificado);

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
    public async Task EjecutarAsync_ConBaseUrlVacia_DeberiaRetornarListaVaciaYLoguearError()
    {
        const string numeroCertificado = "CERT-123";
        var opciones = new AffinityClienteOptions { BaseUrl = "" };
        _mockOpcionesAffinity.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();

        var resultado = await _casoDeUso.EjecutarAsync(numeroCertificado);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error inesperado")),
                It.Is<InvalidOperationException>(ex => ex.Message.Contains("BaseUrl no está configurado")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarDependientes()
    {
        const string numeroCertificado = "CERT-123";
        const string token = "token-test-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity(token);

        var dependientesEsperados = new List<DependienteAffinityDto>
        {
            new()
            {
                Dependent_id = 1,
                Identification = "1234567890",
                Identification_type = "C",
                Names = "Juan",
                Surnames = "Pérez",
                Birthdate = "01-01-2000",
                Relationship = "Hijo/a",
                Gender = "M",
                Age = 24
            }
        };

        var respuestaWrapper = new DependientesAffinityRespuesta
        {
            Status = true,
            Data = dependientesEsperados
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
                    r.Url.Contains("api/dependents") &&
                    r.Url.Contains(numeroCertificado) &&
                    r.Metodo == "GET" &&
                    r.Encabezados != null &&
                    r.Encabezados.ContainsKey("Authorization") &&
                    r.Encabezados["Authorization"] == $"Bearer {token}"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(numeroCertificado);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(dependientesEsperados[0].Dependent_id, resultado[0].Dependent_id);
        Assert.Equal(dependientesEsperados[0].Identification, resultado[0].Identification);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCode404_DeberiaRetornarListaVacia()
    {
        const string numeroCertificado = "CERT-123";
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

        var resultado = await _casoDeUso.EjecutarAsync(numeroCertificado);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("No se encontraron dependientes")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCode500_DeberiaRetornarListaVacia()
    {
        const string numeroCertificado = "CERT-123";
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

        var resultado = await _casoDeUso.EjecutarAsync(numeroCertificado);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Error al consultar dependientes desde Affinity")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusFalse_DeberiaRetornarListaVacia()
    {
        const string numeroCertificado = "CERT-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaWrapper = new DependientesAffinityRespuesta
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

        var resultado = await _casoDeUso.EjecutarAsync(numeroCertificado);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Affinity retornó status false")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaNull_DeberiaRetornarListaVacia()
    {
        const string numeroCertificado = "CERT-123";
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

        var resultado = await _casoDeUso.EjecutarAsync(numeroCertificado);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConJsonInvalido_DeberiaRetornarListaVacia()
    {
        const string numeroCertificado = "CERT-123";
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

        var resultado = await _casoDeUso.EjecutarAsync(numeroCertificado);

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
        const string numeroCertificado = "CERT-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await _casoDeUso.EjecutarAsync(numeroCertificado);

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
    public async Task EjecutarAsync_ConBaseUrlSinBarraFinal_DeberiaAgregarBarra()
    {
        const string numeroCertificado = "CERT-123";
        const string baseUrl = "https://api-affinity.test";
        var opciones = new AffinityClienteOptions { BaseUrl = baseUrl };
        _mockOpcionesAffinity.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new DependientesAffinityRespuesta
            {
                Status = true,
                Data = new List<DependienteAffinityDto>()
            }))
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        await _casoDeUso.EjecutarAsync(numeroCertificado);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url == $"{baseUrl}/api/dependents/{numeroCertificado}"),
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
