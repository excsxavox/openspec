using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Ventas.Nucleo.Venta.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Affinity.CasosDeUso;

/// <summary>
/// Pruebas unitarias para RegistrarPersonaAffinityCasoDeUso.
/// </summary>
public class RegistrarPersonaAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioVentaAffinity> _mockServicioAffinity;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly RegistrarPersonaAffinityCasoDeUso _casoDeUso;

    public RegistrarPersonaAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockServicioAffinity = new Mock<IServicioVentaAffinity>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new RegistrarPersonaAffinityCasoDeUso(
            _mockServicioAffinity.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RegistrarPersonaAffinityCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("servicioVentaAffinity", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RegistrarPersonaAffinityCasoDeUso(_mockServicioAffinity.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoAffinityRespondeExitosamente_DeberiaRetornarExitoso()
    {
        var request = new RegistrarPersonaAffinityRequest(
            CodigoIdentificacion: "CED",
            Identificacion: "1234567890",
            Nombre: "Juan",
            Apellido: "Pérez",
            GeneroId: 1,
            FechaNacimiento: "1990-01-01",
            ProvinciaId: 1,
            VendedorId: 1,
            ZonificacionId: null,
            CiudadId: 1,
            Direccion: "Calle 1",
            Telefono: "0991234567",
            TipoTelefonoAcronimo: "CEL",
            Email: "juan@test.com",
            DetallePlanId: 1,
            TipoCuentaId: 1,
            NumeroCuenta: "123456",
            AceptacionDigital: true,
            Titular: null);

        var jsonResponse = "{\"contract_id\":100,\"certificate_number\":\"CERT-001\"}";
        _mockServicioAffinity
            .Setup(s => s.RegistrarPersonaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, jsonResponse, (string?)null));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoAffinityRespondeConError_DeberiaRetornarNoExitoso()
    {
        var request = new RegistrarPersonaAffinityRequest(
            CodigoIdentificacion: "CED",
            Identificacion: "1234567890",
            Nombre: "Juan",
            Apellido: "Pérez",
            GeneroId: 1,
            FechaNacimiento: "1990-01-01",
            ProvinciaId: 1,
            VendedorId: 1,
            ZonificacionId: null,
            CiudadId: 1,
            Direccion: "Calle 1",
            Telefono: "0991234567",
            TipoTelefonoAcronimo: "CEL",
            Email: "juan@test.com",
            DetallePlanId: 1,
            TipoCuentaId: 1,
            NumeroCuenta: "123456",
            AceptacionDigital: true,
            Titular: null);

        _mockServicioAffinity
            .Setup(s => s.RegistrarPersonaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, (string?)null, "Error de Affinity"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.NotNull(resultado.MensajeError);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoLanzaExcepcion_DeberiaRetornarNoExitosoYLoguear()
    {
        var request = new RegistrarPersonaAffinityRequest(
            CodigoIdentificacion: "CED",
            Identificacion: "1234567890",
            Nombre: "Juan",
            Apellido: "Pérez",
            GeneroId: 1,
            FechaNacimiento: "1990-01-01",
            ProvinciaId: 1,
            VendedorId: 1,
            ZonificacionId: null,
            CiudadId: 1,
            Direccion: "Calle 1",
            Telefono: "0991234567",
            TipoTelefonoAcronimo: "CEL",
            Email: "juan@test.com",
            DetallePlanId: 1,
            TipoCuentaId: 1,
            NumeroCuenta: "123456",
            AceptacionDigital: true,
            Titular: null);

        _mockServicioAffinity
            .Setup(s => s.RegistrarPersonaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
