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
using Xunit;

namespace SaludSa.ConexionExterna.Core.Tests.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerIncidentesCustomerSupportCasoDeUso"/>.
/// </summary>
public class ObtenerIncidentesCustomerSupportCasoDeUsoTests
{
    private static readonly string BaseUrl = "https://api.ejemplo.com/";

    private readonly Mock<IClienteHttpExterno> _clienteHttpMock;
    private readonly Mock<IAffinityClientePort> _affinityClienteMock;
    private readonly Mock<ILoggerPort> _loggerMock;
    private readonly IOptions<CustomerSupportClienteOptions> _opciones;

    public ObtenerIncidentesCustomerSupportCasoDeUsoTests()
    {
        _clienteHttpMock = new Mock<IClienteHttpExterno>();
        _affinityClienteMock = new Mock<IAffinityClientePort>();
        _loggerMock = new Mock<ILoggerPort>();
        _opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl });
    }

    private static ObtenerIncidentesCustomerSupportCasoDeUso CrearCasoDeUso(
        IClienteHttpExterno? cliente = null,
        IOptions<CustomerSupportClienteOptions>? opciones = null,
        IAffinityClientePort? affinity = null,
        ILoggerPort? logger = null)
    {
        return new ObtenerIncidentesCustomerSupportCasoDeUso(
            cliente ?? Mock.Of<IClienteHttpExterno>(),
            opciones ?? Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl }),
            affinity ?? Mock.Of<IAffinityClientePort>(),
            logger ?? Mock.Of<ILoggerPort>());
    }

    [Fact]
    public void Constructor_ConClienteNull_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ObtenerIncidentesCustomerSupportCasoDeUso(
                null!,
                _opciones,
                _affinityClienteMock.Object,
                _loggerMock.Object));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EjecutarAsync_ClientIdNuloOVacio_DevuelveListaVaciaYRegistraWarning(string? clientId)
    {
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object,
            _loggerMock.Object);

        var resultado = await sut.EjecutarAsync(clientId!);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _loggerMock.Verify(
            x => x.Warning(It.Is<string>(s => s.Contains("client_id vacío")), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
        _affinityClienteMock.Verify(x => x.AutenticarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_BaseUrlVacia_LanzaInvalidOperationException()
    {
        var opcionesVacias = Options.Create(new CustomerSupportClienteOptions { BaseUrl = "" });
        var sut = CrearCasoDeUso(_clienteHttpMock.Object, opcionesVacias, _affinityClienteMock.Object, _loggerMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.EjecutarAsync("cliente-1"));
    }

    [Fact]
    public async Task EjecutarAsync_AutenticacionFalla_DevuelveListaVaciaYRegistraError()
    {
        _affinityClienteMock
            .Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Token no disponible"));
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object,
            _loggerMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _loggerMock.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("autenticar con Affinity")), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
        _clienteHttpMock.Verify(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta404_DevuelveListaVacia()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta { CodigoEstado = 404, Contenido = Array.Empty<byte>() });
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object,
            _loggerMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(500)]
    public async Task EjecutarAsync_CodigoEstadoNoExitoso_DevuelveListaVacia(int codigoEstado)
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = codigoEstado,
                Contenido = Encoding.UTF8.GetBytes("Error del servidor")
            });
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object,
            _loggerMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta200ConStatusFalse_DevuelveListaVacia()
    {
        var json = JsonSerializer.Serialize(new { status = false, message = "Error de negocio" });
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(json)
            });
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object,
            _loggerMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta200ConStatusTrueYData_DevuelveListaDeIncidentes()
    {
        var data = new List<IncidenteCustomerSupportDto>
        {
            new()
            {
                Title = "Incidente prueba",
                Status = "Abierto",
                NotificationDate = "2025-01-15T10:00:00Z",
                IncidentDate = "2025-01-14T09:00:00Z",
                IncidentNumber = 1001,
                CompanyId = 1,
                CompanyName = "Compañía",
                PlanId = 2,
                PlanName = "Plan",
                Observation = "Obs",
                Operator = "Op1",
                EntryDate = "2025-01-15T08:00:00Z"
            }
        };
        var wrapper = new { status = true, data };
        var json = JsonSerializer.Serialize(wrapper);
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(json)
            });
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object,
            _loggerMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Incidente prueba", resultado[0].Title);
        Assert.Equal(1001, resultado[0].IncidentNumber);
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta200ConDataNula_DevuelveListaVacia()
    {
        var json = JsonSerializer.Serialize(new { status = true, data = (List<IncidenteCustomerSupportDto>?)null });
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes(json)
            });
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object,
            _loggerMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_JsonInvalido_DevuelveListaVaciaYRegistraError()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LlamadaExternaRespuesta
            {
                CodigoEstado = 200,
                Contenido = Encoding.UTF8.GetBytes("no es json válido {{{")
            });
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object,
            _loggerMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _loggerMock.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("deserializar")), It.IsAny<JsonException>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ClienteHttpLanzaExcepcion_DevuelveListaVaciaYRegistraError()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Timeout"));
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object,
            _loggerMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _loggerMock.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("inesperado")), It.IsAny<Exception>()),
            Times.Once);
    }
}
