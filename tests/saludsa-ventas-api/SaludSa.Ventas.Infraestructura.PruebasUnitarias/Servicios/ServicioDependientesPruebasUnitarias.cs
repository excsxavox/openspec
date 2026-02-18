using System.Text.Json;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioDependientes"/>.
/// </summary>
public class ServicioDependientesPruebasUnitarias
{
    private readonly Mock<IServicioConexionExterna> _mockServicioConexionExterna;
    private readonly Mock<IOptions<AffinityClienteOptions>> _mockOpcionesAffinity;
    private readonly Mock<IAffinityClientePort> _mockAffinityCliente;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioDependientesPruebasUnitarias()
    {
        _mockServicioConexionExterna = new Mock<IServicioConexionExterna>();
        _mockOpcionesAffinity = new Mock<IOptions<AffinityClienteOptions>>();
        _mockAffinityCliente = new Mock<IAffinityClientePort>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ServicioDependientes CrearServicio(
        IServicioConexionExterna servicioConexionExterna,
        IOptions<AffinityClienteOptions> opcionesAffinity,
        IAffinityClientePort affinityCliente,
        ILoggerPort logger)
    {
        return new ServicioDependientes(servicioConexionExterna, opcionesAffinity, affinityCliente, logger);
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

    [Fact]
    public void Constructor_ConServicioConexionExternaNull_DeberiaLanzarArgumentNullException()
    {
        ConfigurarOpcionesAffinity();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(null!, _mockOpcionesAffinity.Object, _mockAffinityCliente.Object, _mockLogger.Object));

        Assert.Equal("servicioConexionExterna", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesAffinityNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(_mockServicioConexionExterna.Object, null!, _mockAffinityCliente.Object, _mockLogger.Object));

        Assert.Equal("opcionesAffinity", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConAffinityClienteNull_DeberiaLanzarArgumentNullException()
    {
        ConfigurarOpcionesAffinity();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(_mockServicioConexionExterna.Object, _mockOpcionesAffinity.Object, null!, _mockLogger.Object));

        Assert.Equal("affinityCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        ConfigurarOpcionesAffinity();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(_mockServicioConexionExterna.Object, _mockOpcionesAffinity.Object, _mockAffinityCliente.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConNumeroCertificadoVacio_DeberiaRetornarListaVaciaYLoguearWarning()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();
        var servicio = CrearServicio(
            _mockServicioConexionExterna.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync("   ");

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("número de certificado vacío")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("NumeroCertificado"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConErrorDeAutenticacion_DeberiaRetornarListaVaciaYLoguearError()
    {
        ConfigurarOpcionesAffinity();
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de autenticación"));

        var servicio = CrearServicio(
            _mockServicioConexionExterna.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync("CERT123");

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al autenticar con Affinity")),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("NumeroCertificado"))),
            Times.Once);
        _mockServicioConexionExterna.Verify(s => s.EjecutarGetAsync(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConBaseUrlVacia_DeberiaLanzarInvalidOperationException()
    {
        var opciones = new AffinityClienteOptions { BaseUrl = string.Empty };
        _mockOpcionesAffinity.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();

        var servicio = CrearServicio(
            _mockServicioConexionExterna.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerDependientesAsync("CERT123"));

        Assert.Contains("AffinityClienteOptions.BaseUrl", ex.Message);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRespuestaExitosa_DeberiaRetornarDependientes()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var dependientesEsperados = new List<DependienteExternoDto>
        {
            new()
            {
                Dependent_id = 1,
                Identification = "1234567890",
                Identification_type = "Cédula",
                Names = "Juan",
                Surnames = "Pérez",
                Relationship = "Hijo",
                Gender = "M",
                Age = 10
            }
        };

        var respuestaJson = JsonSerializer.Serialize(new
        {
            status = true,
            data = dependientesEsperados
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        var respuesta = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = respuestaJson,
            TipoContenido = "application/json"
        };

        _mockServicioConexionExterna
            .Setup(s => s.EjecutarGetAsync(
                It.Is<string>(url => url.Contains("api/dependents/CERT123")),
                It.Is<Dictionary<string, string>>(h => h.ContainsKey("Authorization") && h["Authorization"].Contains("Bearer token-test-123")),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var servicio = CrearServicio(
            _mockServicioConexionExterna.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync("CERT123");

        Assert.Single(resultado);
        Assert.Equal(1, resultado[0].Dependent_id);
        Assert.Equal("Juan", resultado[0].Names);
        _mockAffinityCliente.Verify(a => a.AutenticarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRespuesta404_DeberiaRetornarListaVaciaYLoguearInfo()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuesta = new LlamadaExternaRespuesta
        {
            CodigoEstado = 404,
            Contenido = "Not Found",
            TipoContenido = "text/plain"
        };

        _mockServicioConexionExterna
            .Setup(s => s.EjecutarGetAsync(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var servicio = CrearServicio(
            _mockServicioConexionExterna.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync("CERT123");

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(s => s.Contains("No se encontraron dependientes")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("NumeroCertificado"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRespuesta500_DeberiaRetornarListaVaciaYLoguearWarning()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuesta = new LlamadaExternaRespuesta
        {
            CodigoEstado = 500,
            Contenido = "Internal Server Error",
            TipoContenido = "text/plain"
        };

        _mockServicioConexionExterna
            .Setup(s => s.EjecutarGetAsync(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var servicio = CrearServicio(
            _mockServicioConexionExterna.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync("CERT123");

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Error al consultar dependientes")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("StatusCode"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRespuestaStatusFalse_DeberiaRetornarListaVaciaYLoguearWarning()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaJson = JsonSerializer.Serialize(new
        {
            status = false,
            message = "Error al procesar",
            error = new { message = "Error específico" }
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        var respuesta = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = respuestaJson,
            TipoContenido = "application/json"
        };

        _mockServicioConexionExterna
            .Setup(s => s.EjecutarGetAsync(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var servicio = CrearServicio(
            _mockServicioConexionExterna.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync("CERT123");

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("status false")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Status"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRespuestaNula_DeberiaRetornarListaVaciaYLoguearWarning()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuesta = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = "null",
            TipoContenido = "application/json"
        };

        _mockServicioConexionExterna
            .Setup(s => s.EjecutarGetAsync(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var servicio = CrearServicio(
            _mockServicioConexionExterna.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync("CERT123");

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Respuesta nula")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("NumeroCertificado"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConErrorDeDeserializacion_DeberiaRetornarListaVaciaYLoguearError()
    {
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuesta = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = "{json inválido}",
            TipoContenido = "application/json"
        };

        _mockServicioConexionExterna
            .Setup(s => s.EjecutarGetAsync(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var servicio = CrearServicio(
            _mockServicioConexionExterna.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync("CERT123");

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al deserializar respuesta")),
                It.IsAny<JsonException>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("NumeroCertificado"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConBaseUrlSinBarraFinal_DeberiaAgregarla()
    {
        ConfigurarOpcionesAffinity("https://api-affinity.test"); // Sin barra final
        ConfigurarTokenAffinity();

        var respuesta = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = JsonSerializer.Serialize(new { status = true, data = new List<DependienteExternoDto>() }),
            TipoContenido = "application/json"
        };

        _mockServicioConexionExterna
            .Setup(s => s.EjecutarGetAsync(
                It.Is<string>(url => url == "https://api-affinity.test/api/dependents/CERT123"),
                It.IsAny<Dictionary<string, string>>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var servicio = CrearServicio(
            _mockServicioConexionExterna.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);

        await servicio.ObtenerDependientesAsync("CERT123");

        _mockServicioConexionExterna.Verify(
            s => s.EjecutarGetAsync(
                It.Is<string>(url => url == "https://api-affinity.test/api/dependents/CERT123"),
                It.IsAny<Dictionary<string, string>>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
