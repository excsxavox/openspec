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
/// Pruebas unitarias para <see cref="ObtenerCitasCustomerSupportCasoDeUso"/>.
/// </summary>
public class ObtenerCitasCustomerSupportCasoDeUsoPruebasUnitarias
{
    private static readonly string BaseUrl = "https://api.ejemplo.com/";

    private readonly Mock<IClienteHttpExterno> _clienteHttpMock;
    private readonly Mock<IAffinityClientePort> _affinityClienteMock;
    private readonly IOptions<CustomerSupportClienteOptions> _opciones;

    public ObtenerCitasCustomerSupportCasoDeUsoPruebasUnitarias()
    {
        _clienteHttpMock = new Mock<IClienteHttpExterno>();
        _affinityClienteMock = new Mock<IAffinityClientePort>();
        _opciones = Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl });
    }

    private static ObtenerCitasCustomerSupportCasoDeUso CrearCasoDeUso(
        IClienteHttpExterno? cliente = null,
        IOptions<CustomerSupportClienteOptions>? opciones = null,
        IAffinityClientePort? affinity = null)
    {
        return new ObtenerCitasCustomerSupportCasoDeUso(
            cliente ?? Mock.Of<IClienteHttpExterno>(),
            opciones ?? Options.Create(new CustomerSupportClienteOptions { BaseUrl = BaseUrl }),
            affinity ?? Mock.Of<IAffinityClientePort>());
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
            _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync(clientId!);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _affinityClienteMock.Verify(x => x.AutenticarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_BaseUrlVacia_LanzaInvalidOperationException()
    {
        var opcionesVacias = Options.Create(new CustomerSupportClienteOptions { BaseUrl = "" });
        var sut = CrearCasoDeUso(_clienteHttpMock.Object, opcionesVacias, _affinityClienteMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.EjecutarAsync("cliente-1"));
    }

    [Fact]
    public async Task EjecutarAsync_AutenticacionFalla_LanzaInvalidOperationException()
    {
        _affinityClienteMock
            .Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Token no disponible"));
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync("cliente-1"));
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
            _affinityClienteMock.Object);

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
            _affinityClienteMock.Object);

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
            _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta200ConStatusTrueYData_DevuelveListaDeCitas()
    {
        var data = new List<CitaCustomerSupportDto>
        {
            new()
            {
                Title = "Cita prueba",
                PatientName = "Paciente",
                RelationshipPatient = "Titular",
                CompanyId = 1,
                PlanId = 2,
                CompanyName = "Compañía",
                PlanName = "Plan",
                AppointmentDate = "2025-02-01T10:00:00Z",
                SpecialtyName = "Medicina general",
                City = "Quito",
                Clinic = "Clínica Sur",
                Doctor = "Dr. Pérez",
                User = "usuario1",
                EventDate = "2025-02-01T09:00:00Z",
                SpecialtyType = "Presencial",
                Status = "Confirmada",
                PromotionBenefitName = "Ninguno"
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
            _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Cita prueba", resultado[0].Title);
        Assert.Equal("Paciente", resultado[0].PatientName);
        Assert.Equal("Quito", resultado[0].City);
    }

    [Fact]
    public async Task EjecutarAsync_Respuesta200ConDataNula_DevuelveListaVacia()
    {
        var json = JsonSerializer.Serialize(new { status = true, data = (List<CitaCustomerSupportDto>?)null });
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
            _affinityClienteMock.Object);

        var resultado = await sut.EjecutarAsync("cliente-1");

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_JsonInvalido_LanzaInvalidOperationException()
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
            _affinityClienteMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync("cliente-1"));
    }

    [Fact]
    public async Task EjecutarAsync_ClienteHttpLanzaExcepcion_LanzaInvalidOperationException()
    {
        _affinityClienteMock.Setup(x => x.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync("token");
        _clienteHttpMock
            .Setup(x => x.EjecutarAsync(It.IsAny<LlamadaExternaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Timeout"));
        var sut = CrearCasoDeUso(
            _clienteHttpMock.Object,
            _opciones,
            _affinityClienteMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync("cliente-1"));
    }
}
