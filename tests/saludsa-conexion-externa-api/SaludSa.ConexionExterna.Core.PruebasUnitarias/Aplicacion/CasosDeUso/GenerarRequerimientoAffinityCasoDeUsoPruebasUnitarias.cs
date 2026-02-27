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
/// Pruebas unitarias para <see cref="GenerarRequerimientoAffinityCasoDeUso"/>.
/// </summary>
public class GenerarRequerimientoAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteHttpExterno> _mockClienteHttpExterno;
    private readonly Mock<IOptions<AffinityClienteOptions>> _mockOpcionesAffinity;
    private readonly Mock<IAffinityClientePort> _mockAffinityCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly GenerarRequerimientoAffinityCasoDeUso _casoDeUso;

    public GenerarRequerimientoAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockClienteHttpExterno = new Mock<IClienteHttpExterno>();
        _mockOpcionesAffinity = new Mock<IOptions<AffinityClienteOptions>>();
        _mockAffinityCliente = new Mock<IAffinityClientePort>();
        _mockLogger = new Mock<ILoggerPort>();

        _casoDeUso = new GenerarRequerimientoAffinityCasoDeUso(
            _mockClienteHttpExterno.Object,
            _mockOpcionesAffinity.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteHttpExternoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GenerarRequerimientoAffinityCasoDeUso(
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
            new GenerarRequerimientoAffinityCasoDeUso(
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
            new GenerarRequerimientoAffinityCasoDeUso(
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
            new GenerarRequerimientoAffinityCasoDeUso(
                _mockClienteHttpExterno.Object,
                _mockOpcionesAffinity.Object,
                _mockAffinityCliente.Object,
                null!));

        Assert.Equal("logger", ex.ParamName);
    }

    #endregion

    #region Validaciones de entrada

    [Fact]
    public async Task EjecutarAsync_ConCompanyIdInvalido_DeberiaRetornarNull()
    {
        ConfigurarOpcionesAffinity();

        var solicitud = new GenerarRequerimientoAffinityRequest
        {
            CompanyId = -1,
            Identification = "1306753698",
            ClientId = 123,
            TypeRequirementId = 1,
            RequesterTypeId = "2",
            ContractId = 456,
            RelationshipRequester = "Titular",
            RequesterName = "Juan Pérez",
            ContactPhone = "0999999999"
        };

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("company_id inválido")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConCompanyIdCero_DeberiaRetornarNull()
    {
        ConfigurarOpcionesAffinity();

        var solicitud = new GenerarRequerimientoAffinityRequest
        {
            CompanyId = 0,
            Identification = "1306753698",
            ClientId = 123,
            TypeRequirementId = 1,
            RequesterTypeId = "2",
            ContractId = 456,
            RelationshipRequester = "Titular",
            RequesterName = "Juan Pérez",
            ContactPhone = "0999999999"
        };

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionVacia_DeberiaRetornarNull()
    {
        ConfigurarOpcionesAffinity();

        var solicitud = new GenerarRequerimientoAffinityRequest
        {
            CompanyId = 9,
            Identification = "",
            ClientId = 123,
            TypeRequirementId = 1,
            RequesterTypeId = "2",
            ContractId = 456,
            RelationshipRequester = "Titular",
            RequesterName = "Juan Pérez",
            ContactPhone = "0999999999"
        };

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("identificación vacía")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionNull_DeberiaRetornarNull()
    {
        ConfigurarOpcionesAffinity();

        var solicitud = new GenerarRequerimientoAffinityRequest
        {
            CompanyId = 9,
            Identification = null!,
            ClientId = 123,
            TypeRequirementId = 1,
            RequesterTypeId = "2",
            ContractId = 456,
            RelationshipRequester = "Titular",
            RequesterName = "Juan Pérez",
            ContactPhone = "0999999999"
        };

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConClientIdInvalido_DeberiaRetornarNull()
    {
        ConfigurarOpcionesAffinity();

        var solicitud = new GenerarRequerimientoAffinityRequest
        {
            CompanyId = 9,
            Identification = "1306753698",
            ClientId = -5,
            TypeRequirementId = 1,
            RequesterTypeId = "2",
            ContractId = 456,
            RelationshipRequester = "Titular",
            RequesterName = "Juan Pérez",
            ContactPhone = "0999999999"
        };

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("client_id inválido")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConClientIdCero_DeberiaRetornarNull()
    {
        ConfigurarOpcionesAffinity();

        var solicitud = new GenerarRequerimientoAffinityRequest
        {
            CompanyId = 9,
            Identification = "1306753698",
            ClientId = 0,
            TypeRequirementId = 1,
            RequesterTypeId = "2",
            ContractId = 456,
            RelationshipRequester = "Titular",
            RequesterName = "Juan Pérez",
            ContactPhone = "0999999999"
        };

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequesterTypeIdVacio_DeberiaRetornarNull()
    {
        ConfigurarOpcionesAffinity();

        var solicitud = new GenerarRequerimientoAffinityRequest
        {
            CompanyId = 9,
            Identification = "1306753698",
            ClientId = 123,
            TypeRequirementId = 1,
            RequesterTypeId = "",
            ContractId = 456,
            RelationshipRequester = "Titular",
            RequesterName = "Juan Pérez",
            ContactPhone = "0999999999"
        };

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("requester_type_id vacío")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequesterTypeIdSoloEspacios_DeberiaRetornarNull()
    {
        ConfigurarOpcionesAffinity();

        var solicitud = new GenerarRequerimientoAffinityRequest
        {
            CompanyId = 9,
            Identification = "1306753698",
            ClientId = 123,
            TypeRequirementId = 1,
            RequesterTypeId = "   ",
            ContractId = 456,
            RelationshipRequester = "Titular",
            RequesterName = "Juan Pérez",
            ContactPhone = "0999999999"
        };

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
    }

    #endregion

    #region Autenticación

    [Fact]
    public async Task EjecutarAsync_ConErrorDeAutenticacion_DeberiaRetornarNull()
    {
        var solicitud = CrearSolicitudValida();
        ConfigurarOpcionesAffinity();
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de autenticación"));

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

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
        var solicitud = CrearSolicitudValida();
        var opciones = new AffinityClienteOptions { BaseUrl = "" };
        _mockOpcionesAffinity.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error inesperado")),
                It.Is<InvalidOperationException>(ex => ex.Message.Contains("BaseUrl no está configurado")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region Éxito

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarRequerimientoGenerado()
    {
        var solicitud = CrearSolicitudValida();
        const string token = "token-test-123";
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity(token);

        var requerimientoEsperado = new GenerarRequerimientoAffinityDto
        {
            RequirementFlowEventId = 789
        };

        var respuestaWrapper = new GenerarRequerimientoAffinityRespuesta
        {
            Status = true,
            Data = requerimientoEsperado
        };

        var respuestaJson = JsonSerializer.Serialize(respuestaWrapper, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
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
                    r.Url.Contains("CustomerSupport/requirement") &&
                    r.Metodo == "POST" &&
                    r.Cuerpo != null &&
                    r.Cuerpo.Contains("\"company_id\":9") &&
                    r.Encabezados != null &&
                    r.Encabezados.ContainsKey("Authorization") &&
                    r.Encabezados["Authorization"] == $"Bearer {token}"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.Equal(requerimientoEsperado.RequirementFlowEventId, resultado.RequirementFlowEventId);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlSinBarraFinal_DeberiaAgregarBarra()
    {
        var solicitud = CrearSolicitudValida();
        const string baseUrl = "https://api-affinity.test";
        var opciones = new AffinityClienteOptions { BaseUrl = baseUrl };
        _mockOpcionesAffinity.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new GenerarRequerimientoAffinityRespuesta
            {
                Status = true,
                Data = new GenerarRequerimientoAffinityDto { RequirementFlowEventId = 1 }
            }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }))
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        await _casoDeUso.EjecutarAsync(solicitud);

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url == $"{baseUrl}/CustomerSupport/requirement"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConObservationOpcional_DeberiaGenerarCorrectamente()
    {
        var solicitud = CrearSolicitudValida();
        solicitud = solicitud with { Observation = "Observacion opcional" };
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new GenerarRequerimientoAffinityRespuesta
            {
                Status = true,
                Data = new GenerarRequerimientoAffinityDto { RequirementFlowEventId = 1 }
            }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }))
        };

        LlamadaExternaRequest? requestCapturado = null;
        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .Callback<LlamadaExternaRequest, CancellationToken>((req, _) => requestCapturado = req)
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.NotNull(requestCapturado);
        Assert.NotNull(requestCapturado.Cuerpo);
        // Verificar que el campo observation está presente en el JSON serializado
        Assert.Contains("observation", requestCapturado.Cuerpo, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("opcional", requestCapturado.Cuerpo, StringComparison.OrdinalIgnoreCase);
        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Códigos de estado HTTP

    [Fact]
    public async Task EjecutarAsync_ConStatusCode400_DeberiaRetornarNull()
    {
        var solicitud = CrearSolicitudValida();
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 400,
            Contenido = Encoding.UTF8.GetBytes("Bad Request")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Error al generar requerimiento")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCode500_DeberiaRetornarNull()
    {
        var solicitud = CrearSolicitudValida();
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

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Error al generar requerimiento")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCodeNo2xx_DeberiaRetornarNull()
    {
        var solicitud = CrearSolicitudValida();
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 300,
            Contenido = Encoding.UTF8.GetBytes("Redirect")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Error al generar requerimiento")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region Respuestas de Affinity

    [Fact]
    public async Task EjecutarAsync_ConStatusFalse_DeberiaRetornarNull()
    {
        var solicitud = CrearSolicitudValida();
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaWrapper = new GenerarRequerimientoAffinityRespuesta
        {
            Status = false,
            Message = "Error en la generación",
            Error = new ErrorInfoDto { Message = "Error específico" }
        };

        var respuestaJson = JsonSerializer.Serialize(respuestaWrapper, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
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

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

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
        var solicitud = CrearSolicitudValida();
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

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Respuesta nula")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConDataNull_DeberiaRetornarNull()
    {
        var solicitud = CrearSolicitudValida();
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        var respuestaWrapper = new GenerarRequerimientoAffinityRespuesta
        {
            Status = true,
            Data = null
        };

        var respuestaJson = JsonSerializer.Serialize(respuestaWrapper, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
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

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
    }

    #endregion

    #region Errores de deserialización

    [Fact]
    public async Task EjecutarAsync_ConJsonInvalido_DeberiaRetornarNull()
    {
        var solicitud = CrearSolicitudValida();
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

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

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
        var solicitud = CrearSolicitudValida();
        ConfigurarOpcionesAffinity();
        ConfigurarTokenAffinity();

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error inesperado")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region Métodos helper privados

    private static GenerarRequerimientoAffinityRequest CrearSolicitudValida()
    {
        return new GenerarRequerimientoAffinityRequest
        {
            CompanyId = 9,
            Identification = "1306753698",
            ClientId = 123,
            TypeRequirementId = 1,
            RequesterTypeId = "2",
            ContractId = 456,
            RelationshipRequester = "Titular",
            RequesterName = "Juan Pérez",
            ContactPhone = "0999999999",
            Observation = ""
        };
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

    #endregion
}
