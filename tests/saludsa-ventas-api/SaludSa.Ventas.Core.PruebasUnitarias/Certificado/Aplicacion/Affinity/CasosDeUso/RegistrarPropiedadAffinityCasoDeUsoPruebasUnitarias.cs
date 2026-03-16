using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Ventas.Nucleo.Venta.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Affinity.CasosDeUso;

/// <summary>
/// Pruebas unitarias para RegistrarPropiedadAffinityCasoDeUso.
/// </summary>
public class RegistrarPropiedadAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioVentaAffinity> _mockServicioAffinity;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly RegistrarPropiedadAffinityCasoDeUso _casoDeUso;

    public RegistrarPropiedadAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockServicioAffinity = new Mock<IServicioVentaAffinity>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new RegistrarPropiedadAffinityCasoDeUso(
            _mockServicioAffinity.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RegistrarPropiedadAffinityCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("servicioVentaAffinity", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RegistrarPropiedadAffinityCasoDeUso(_mockServicioAffinity.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoAffinityRespondeExitosamente_DeberiaRetornarExitoso()
    {
        var request = new RegistrarPropiedadAffinityRequest(
            CodigoIdentificacion: "CED",
            Identificacion: "1234567890",
            Nombre: "Juan",
            Apellido: "Pérez",
            FechaNacimiento: "1990-01-01",
            VendedorId: 1,
            DetallePlanId: 1,
            ProvinciaId: 1,
            CiudadId: 1,
            TipoCuentaId: 1,
            NumeroCuenta: "9876543210",
            TieneCoberturaContenido: true,
            TieneCoberturaEstructura: false,
            EstructuraId: null,
            NombreNegocio: null,
            Direccion: "Calle 1",
            Email: "test@test.com",
            CuentaOnlineId: null,
            AnoConstruccion: "2020",
            NumeroPisos: 2,
            Telefono: "0991234567",
            TipoTelefonoId: 1,
            CallesPrincipales: null,
            Numeracion: null,
            Facturacion: null,
            Sucursales: null);

        var jsonResponse = "{\"contract_id\":100,\"certificate_number\":\"CERT-001\"}";
        _mockServicioAffinity
            .Setup(s => s.RegistrarPropiedadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, jsonResponse, (string?)null));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoLanzaExcepcion_DeberiaRetornarNoExitosoYLoguear()
    {
        var request = new RegistrarPropiedadAffinityRequest(
            CodigoIdentificacion: "CED",
            Identificacion: "1234567890",
            Nombre: "Juan",
            Apellido: "Pérez",
            FechaNacimiento: "1990-01-01",
            VendedorId: 1,
            DetallePlanId: 1,
            ProvinciaId: 1,
            CiudadId: 1,
            TipoCuentaId: 1,
            NumeroCuenta: "9876543210",
            TieneCoberturaContenido: true,
            TieneCoberturaEstructura: false,
            EstructuraId: null,
            NombreNegocio: null,
            Direccion: "Calle 1",
            Email: "test@test.com",
            CuentaOnlineId: null,
            AnoConstruccion: "2020",
            NumeroPisos: 2,
            Telefono: "0991234567",
            TipoTelefonoId: 1,
            CallesPrincipales: null,
            Numeracion: null,
            Facturacion: null,
            Sucursales: null);

        _mockServicioAffinity
            .Setup(s => s.RegistrarPropiedadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
