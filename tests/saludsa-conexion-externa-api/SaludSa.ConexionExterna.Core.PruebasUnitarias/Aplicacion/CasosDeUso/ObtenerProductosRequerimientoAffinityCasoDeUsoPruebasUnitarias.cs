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
/// Pruebas unitarias para <see cref="ObtenerProductosRequerimientoAffinityCasoDeUso"/>.
/// </summary>
public class ObtenerProductosRequerimientoAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IClienteHttpExterno> _mockClienteHttpExterno;
    private readonly Mock<IOptions<CustomerSupportClienteOptions>> _mockOpcionesCustomerSupport;
    private readonly Mock<IAffinityClientePort> _mockAffinityCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerProductosRequerimientoAffinityCasoDeUso _casoDeUso;

    public ObtenerProductosRequerimientoAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockClienteHttpExterno = new Mock<IClienteHttpExterno>();
        _mockOpcionesCustomerSupport = new Mock<IOptions<CustomerSupportClienteOptions>>();
        _mockAffinityCliente = new Mock<IAffinityClientePort>();
        _mockLogger = new Mock<ILoggerPort>();

        _casoDeUso = new ObtenerProductosRequerimientoAffinityCasoDeUso(
            _mockClienteHttpExterno.Object,
            _mockOpcionesCustomerSupport.Object,
            _mockAffinityCliente.Object,
            _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteHttpExternoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerProductosRequerimientoAffinityCasoDeUso(
                null!,
                _mockOpcionesCustomerSupport.Object,
                _mockAffinityCliente.Object,
                _mockLogger.Object));

        Assert.Equal("clienteHttpExterno", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesCustomerSupportNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerProductosRequerimientoAffinityCasoDeUso(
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
            new ObtenerProductosRequerimientoAffinityCasoDeUso(
                _mockClienteHttpExterno.Object,
                _mockOpcionesCustomerSupport.Object,
                null!,
                _mockLogger.Object));

        Assert.Equal("affinityCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerProductosRequerimientoAffinityCasoDeUso(
                _mockClienteHttpExterno.Object,
                _mockOpcionesCustomerSupport.Object,
                _mockAffinityCliente.Object,
                null!));

        Assert.Equal("logger", ex.ParamName);
    }

    #endregion

    #region Validaciones de entrada

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacio_DeberiaRetornarRespuestaConExitoFalse()
    {
        ConfigurarOpcionesCustomerSupport();

        var resultado = await _casoDeUso.EjecutarAsync(("", "1306753698"));

        Assert.NotNull(resultado);
        Assert.False(resultado.Exito);
        Assert.Contains("compañía", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(resultado.Productos);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("ID de compañía vacío")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaNull_DeberiaRetornarRespuestaConExitoFalse()
    {
        ConfigurarOpcionesCustomerSupport();

        var resultado = await _casoDeUso.EjecutarAsync((null!, "1306753698"));

        Assert.NotNull(resultado);
        Assert.False(resultado.Exito);
        Assert.Empty(resultado.Productos);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionVacia_DeberiaRetornarRespuestaConExitoFalse()
    {
        ConfigurarOpcionesCustomerSupport();

        var resultado = await _casoDeUso.EjecutarAsync(("9", ""));

        Assert.NotNull(resultado);
        Assert.False(resultado.Exito);
        Assert.Contains("identificación", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(resultado.Productos);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("identificación vacía")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionNull_DeberiaRetornarRespuestaConExitoFalse()
    {
        ConfigurarOpcionesCustomerSupport();

        var resultado = await _casoDeUso.EjecutarAsync(("9", null!));

        Assert.NotNull(resultado);
        Assert.False(resultado.Exito);
        Assert.Empty(resultado.Productos);
    }

    #endregion

    #region Autenticación

    [Fact]
    public async Task EjecutarAsync_ConErrorDeAutenticacion_DeberiaRetornarRespuestaConProductosVacios()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        ConfigurarOpcionesCustomerSupport();
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de autenticación"));

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al autenticar con Affinity")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlVacia_DeberiaRetornarRespuestaConProductosVaciosYLoguearError()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        var opciones = new CustomerSupportClienteOptions { BaseUrl = "" };
        _mockOpcionesCustomerSupport.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error inesperado")),
                It.Is<Exception>(ex => ex is InvalidOperationException && ex.Message.Contains("BaseUrl no está configurado")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlSoloEspacios_DeberiaRetornarRespuestaConProductosVacios()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        var opciones = new CustomerSupportClienteOptions { BaseUrl = "   " };
        _mockOpcionesCustomerSupport.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
    }

    #endregion

    #region Éxito

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarProductos()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        const string token = "token-test-123";
        ConfigurarOpcionesCustomerSupport();
        ConfigurarTokenAffinity(token);

        var productosEsperados = new List<ProductoRequerimientoAffinityDto>
        {
            new()
            {
                ProductId = 1,
                ProductName = "Producto Basico",
                ProductGroupId = 10,
                ProductGroupName = "Grupo 1",
                PlanId = 5,
                PlanName = "Plan Básico",
                ClientId = 123,
                StartDate = "2024-01-01",
                EndDate = "2024-12-31",
                ContractId = 456,
                CertificateNumber = "CERT-123",
                StateContractName = "Activo"
            },
            new()
            {
                ProductId = 2,
                ProductName = "Producto Premium",
                ProductGroupId = 10,
                ProductGroupName = "Grupo 1",
                PlanId = 6,
                PlanName = "Plan Premium",
                ClientId = 123,
                StartDate = "2024-06-01",
                EndDate = "2025-05-31",
                ContractId = 789,
                CertificateNumber = "CERT-456",
                StateContractName = "Activo"
            }
        };

        var respuestaWrapper = new ProductosRequerimientoAffinityRespuesta
        {
            Status = true,
            Data = productosEsperados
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
                    r.Url.Contains("api/CustomerSupport/requirement") &&
                    r.Url.Contains($"company_id={idCompania}") &&
                    r.Url.Contains($"identification={identificacion}") &&
                    r.Metodo == "GET" &&
                    r.Encabezados != null &&
                    r.Encabezados.ContainsKey("Authorization") &&
                    r.Encabezados["Authorization"] == $"Bearer {token}"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Equal(2, resultado.Productos.Count);
        Assert.Equal(productosEsperados[0].PlanName, resultado.Productos[0].PlanName);
        Assert.Equal(productosEsperados[0].ClientId, resultado.Productos[0].ClientId);
        Assert.Equal(productosEsperados[1].PlanName, resultado.Productos[1].PlanName);
        Assert.Equal("Productos obtenidos exitosamente", resultado.Mensaje);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlSinBarraFinal_DeberiaAgregarBarra()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        const string baseUrl = "https://api-affinity.test";
        var opciones = new CustomerSupportClienteOptions { BaseUrl = baseUrl };
        _mockOpcionesCustomerSupport.Setup(o => o.Value).Returns(opciones);
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new ProductosRequerimientoAffinityRespuesta
            {
                Status = true,
                Data = new List<ProductoRequerimientoAffinityDto>()
            }))
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        _mockClienteHttpExterno.Verify(
            c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r => r.Url.StartsWith($"{baseUrl}/api/CustomerSupport/requirement")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConListaVacia_DeberiaRetornarListaVacia()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        ConfigurarOpcionesCustomerSupport();
        ConfigurarTokenAffinity();

        var respuestaWrapper = new ProductosRequerimientoAffinityRespuesta
        {
            Status = true,
            Data = new List<ProductoRequerimientoAffinityDto>()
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

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
    }

    #endregion

    #region Códigos de estado HTTP

    [Fact]
    public async Task EjecutarAsync_ConStatusCode404_DeberiaRetornarListaVacia()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        ConfigurarOpcionesCustomerSupport();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 404,
            Contenido = Array.Empty<byte>()
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("No se encontraron productos")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCode500_DeberiaRetornarRespuestaConProductosVacios()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        ConfigurarOpcionesCustomerSupport();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 500,
            Contenido = Encoding.UTF8.GetBytes("Error interno")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Error al consultar productos")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCodeNo2xx_DeberiaRetornarRespuestaConProductosVacios()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        ConfigurarOpcionesCustomerSupport();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 400,
            Contenido = Encoding.UTF8.GetBytes("Bad Request")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Error al consultar productos")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region Respuestas de Affinity

    [Fact]
    public async Task EjecutarAsync_ConStatusFalse_DeberiaRetornarRespuestaConProductosVacios()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        ConfigurarOpcionesCustomerSupport();
        ConfigurarTokenAffinity();

        var respuestaWrapper = new ProductosRequerimientoAffinityRespuesta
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

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("Affinity retornó status false")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaNull_DeberiaRetornarRespuestaConProductosVacios()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        ConfigurarOpcionesCustomerSupport();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes("null")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
    }

    [Fact]
    public async Task EjecutarAsync_ConDataNull_DeberiaRetornarRespuestaConProductosVacios()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        ConfigurarOpcionesCustomerSupport();
        ConfigurarTokenAffinity();

        var respuestaWrapper = new ProductosRequerimientoAffinityRespuesta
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

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
    }

    #endregion

    #region Errores de deserialización

    [Fact]
    public async Task EjecutarAsync_ConJsonInvalido_DeberiaRetornarRespuestaConProductosVacios()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        ConfigurarOpcionesCustomerSupport();
        ConfigurarTokenAffinity();

        var respuestaMock = new LlamadaExternaRespuesta
        {
            CodigoEstado = 200,
            Contenido = Encoding.UTF8.GetBytes("{ json inválido }")
        };

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaMock);

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al deserializar respuesta")),
                It.IsAny<JsonException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelClienteHttp_DeberiaRetornarRespuestaConProductosVacios()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        ConfigurarOpcionesCustomerSupport();
        ConfigurarTokenAffinity();

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await _casoDeUso.EjecutarAsync((idCompania, identificacion));

        Assert.NotNull(resultado);
        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error inesperado")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region Métodos helper privados

    private void ConfigurarOpcionesCustomerSupport(string baseUrl = "https://api-affinity.test/")
    {
        var opciones = new CustomerSupportClienteOptions { BaseUrl = baseUrl };
        _mockOpcionesCustomerSupport.Setup(o => o.Value).Returns(opciones);
    }

    private void ConfigurarTokenAffinity(string token = "token-test-123")
    {
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
    }

    #endregion
}
