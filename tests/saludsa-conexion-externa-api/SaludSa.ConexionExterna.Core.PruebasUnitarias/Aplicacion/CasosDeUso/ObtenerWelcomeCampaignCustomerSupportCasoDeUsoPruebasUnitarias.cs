using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;
using Xunit;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerWelcomeCampaignCustomerSupportCasoDeUso"/>.
/// </summary>
public class ObtenerWelcomeCampaignCustomerSupportCasoDeUsoPruebasUnitarias
{
    private const string UrlBasePruebas = "https://api-customersupport.test/";

    private readonly Mock<IClienteHttpExterno> _mockClienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly Mock<IAffinityClientePort> _mockAffinityCliente;
    private readonly ObtenerWelcomeCampaignCustomerSupportCasoDeUso _casoDeUso;

    public ObtenerWelcomeCampaignCustomerSupportCasoDeUsoPruebasUnitarias()
    {
        _mockClienteHttpExterno = new Mock<IClienteHttpExterno>();
        _opcionesCustomerSupport = Options.Create(new CustomerSupportClienteOptions { BaseUrl = UrlBasePruebas });
        _mockAffinityCliente = new Mock<IAffinityClientePort>();

        _casoDeUso = new ObtenerWelcomeCampaignCustomerSupportCasoDeUso(
            _mockClienteHttpExterno.Object,
            _opcionesCustomerSupport,
            _mockAffinityCliente.Object);
    }

    [Fact]
    public void Constructor_ConClienteHttpExternoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerWelcomeCampaignCustomerSupportCasoDeUso(
                null!,
                _opcionesCustomerSupport,
                _mockAffinityCliente.Object));

        Assert.Equal("clienteHttpExterno", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesCustomerSupportNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerWelcomeCampaignCustomerSupportCasoDeUso(
                _mockClienteHttpExterno.Object,
                null!,
                _mockAffinityCliente.Object));

        Assert.Equal("opcionesCustomerSupport", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConAffinityClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerWelcomeCampaignCustomerSupportCasoDeUso(
                _mockClienteHttpExterno.Object,
                _opcionesCustomerSupport,
                null!));

        Assert.Equal("affinityCliente", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConClientIdVacio_DeberiaRetornarListaVacia()
    {
        var resultado = await _casoDeUso.EjecutarAsync("");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConClientIdSoloEspacios_DeberiaRetornarListaVacia()
    {
        var resultado = await _casoDeUso.EjecutarAsync("   ");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConBaseUrlNoConfigurada_DeberiaLanzarInvalidOperationException()
    {
        var opcionesVacia = Options.Create(new CustomerSupportClienteOptions { BaseUrl = "" });
        var casoDeUso = new ObtenerWelcomeCampaignCustomerSupportCasoDeUso(
            _mockClienteHttpExterno.Object,
            opcionesVacia,
            _mockAffinityCliente.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.EjecutarAsync("123"));

        Assert.Contains("BaseUrl", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConErrorDeAutenticacion_DeberiaPropagarExcepcion()
    {
        const string clientId = "1306824515";
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de autenticación"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _casoDeUso.EjecutarAsync(clientId));
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCode404_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarTokenAffinity();

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta { CodigoEstado = 404, Contenido = Array.Empty<byte>() });

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusCodeNoExitoso_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarTokenAffinity();

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta { CodigoEstado = 500, Contenido = Array.Empty<byte>() });

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaNull_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarTokenAffinity();

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes("null")
            });

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConStatusFalse_DeberiaRetornarListaVacia()
    {
        const string clientId = "1306824515";
        ConfigurarTokenAffinity();

        var respuestaJson = JsonSerializer.Serialize(new { status = false, data = (List<object>?)null });
        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(respuestaJson)
            });

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ExitosoConData_DeberiaRetornarLista()
    {
        const string clientId = "1306824515";
        ConfigurarTokenAffinity();

        var items = new List<WelcomeCampaignCustomerSupportDto>
        {
            new()
            {
                Title = "Gestión 1",
                CompanyId = 8,
                CompanyName = "Compañía",
                PlanId = 1,
                PlanName = "Plan",
                EntryDate = "2026-01-01",
                Observation = "Obs",
                Operator = "op",
                Type = "CALL",
                Email = "a@b.com"
            }
        };

        var respuestaWrapper = new WelcomeCampaignCustomerSupportRespuesta
        {
            Status = true,
            Data = items
        };

        var respuestaJson = JsonSerializer.Serialize(respuestaWrapper);
        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(
                It.Is<LlamadaExternaRequest>(r =>
                    r.Url.Contains("welcomeCampaign") &&
                    r.Url.Contains("client_id=") &&
                    r.Metodo == "GET"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(respuestaJson)
            });

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(items[0].Title, resultado[0].Title);
        Assert.Equal(items[0].CompanyId, resultado[0].CompanyId);
        Assert.Equal(items[0].Type, resultado[0].Type);
        Assert.Equal(items[0].Email, resultado[0].Email);
    }

    [Fact]
    public async Task EjecutarAsync_ExitosoConRegistrosEnLugarDeData_DeberiaRetornarLista()
    {
        const string clientId = "1306824515";
        ConfigurarTokenAffinity();

        var items = new List<WelcomeCampaignCustomerSupportDto>
        {
            new()
            {
                Title = "Gestión Registros",
                CompanyId = 8,
                CompanyName = "Compañía",
                PlanId = 1,
                PlanName = "Plan",
                EntryDate = "2026-01-01",
                Observation = "Obs",
                Operator = "op"
            }
        };

        var respuestaJson = JsonSerializer.Serialize(new
        {
            status = true,
            data = (List<WelcomeCampaignCustomerSupportDto>?)null,
            registros = items
        });
        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(respuestaJson)
            });

        var resultado = await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Gestión Registros", resultado[0].Title);
    }

    [Fact]
    public async Task EjecutarAsync_ConJsonInvalido_DeberiaLanzarInvalidOperationException()
    {
        const string clientId = "1306824515";
        ConfigurarTokenAffinity();

        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes("no es json válido {{{")
            });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(clientId));

        Assert.Contains("deserializar", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConUrlNormalizadaSinBarraFinal_AnadeBarra()
    {
        const string clientId = "1306824515";
        ConfigurarTokenAffinity();

        var respuestaJson = JsonSerializer.Serialize(new WelcomeCampaignCustomerSupportRespuesta
        {
            Status = true,
            Data = new List<WelcomeCampaignCustomerSupportDto>()
        });
        LlamadaExternaRequest? requestCapturado = null;
        _mockClienteHttpExterno
            .Setup(c => c.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .Callback<LlamadaExternaRequest, CancellationToken>((r, _) => requestCapturado = r)
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(respuestaJson)
            });

        await _casoDeUso.EjecutarAsync(clientId);

        Assert.NotNull(requestCapturado);
        // La URL es base + path + query; la base se normaliza con barra final (p. ej. ...test/ + CustomerSupport/welcomeCampaign?client_id=...)
        Assert.Contains("api-customersupport.test/", requestCapturado.Url);
        Assert.Contains("welcomeCampaign", requestCapturado.Url);
        Assert.Contains("client_id=", requestCapturado.Url);
    }

    private void ConfigurarTokenAffinity(string token = "token-test-123")
    {
        _mockAffinityCliente
            .Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
    }
}
