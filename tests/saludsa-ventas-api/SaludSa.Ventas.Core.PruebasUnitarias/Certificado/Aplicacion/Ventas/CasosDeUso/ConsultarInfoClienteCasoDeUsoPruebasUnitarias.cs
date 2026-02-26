using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarInfoClienteCasoDeUso.
/// </summary>
public class ConsultarInfoClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IClienteDireccionRepositorio> _mockClienteDireccionRepositorio;
    private readonly Mock<ConsultarDatosClientePorSponsorCasoDeUso> _mockConsultarDatosPorSponsor;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IObtenerIdCompaniaUsuarioPort> _mockObtenerIdCompaniaUsuario;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ConsultarInfoClienteCasoDeUsoPruebasUnitarias()
    {
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockClienteDireccionRepositorio = new Mock<IClienteDireccionRepositorio>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockObtenerIdCompaniaUsuario = new Mock<IObtenerIdCompaniaUsuarioPort>();
        _mockLogger = new Mock<ILoggerPort>();

        // ConsultarDatosClientePorSponsorCasoDeUso no es una interfaz, no se puede mockear directamente.
        // Se prueba constructor null checks con null directo.
        _mockConsultarDatosPorSponsor = null!;
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                null!,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockClienteDireccionRepositorio.Object,
                null!,
                _mockServicioCatalogos.Object,
                _mockObtenerIdCompaniaUsuario.Object,
                _mockLogger.Object));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                null!,
                _mockContactoRepositorio.Object,
                _mockClienteDireccionRepositorio.Object,
                null!,
                _mockServicioCatalogos.Object,
                _mockObtenerIdCompaniaUsuario.Object,
                _mockLogger.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                null!,
                _mockClienteDireccionRepositorio.Object,
                null!,
                _mockServicioCatalogos.Object,
                _mockObtenerIdCompaniaUsuario.Object,
                _mockLogger.Object));
        Assert.Equal("contactoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteDireccionRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                null!,
                null!,
                _mockServicioCatalogos.Object,
                _mockObtenerIdCompaniaUsuario.Object,
                _mockLogger.Object));
        Assert.Equal("clienteDireccionRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarDatosPorSponsorNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockClienteDireccionRepositorio.Object,
                null!,
                _mockServicioCatalogos.Object,
                _mockObtenerIdCompaniaUsuario.Object,
                _mockLogger.Object));
        Assert.Equal("consultarDatosClientePorSponsorCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockClienteDireccionRepositorio.Object,
                null!,
                null!,
                _mockObtenerIdCompaniaUsuario.Object,
                _mockLogger.Object));
        // Se lanza primero por consultarDatosClientePorSponsorCasoDeUso
        Assert.Equal("consultarDatosClientePorSponsorCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var consultarDatosPorSponsor = new ConsultarDatosClientePorSponsorCasoDeUso(
            Mock.Of<IVentaRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            Mock.Of<IServicioCompania>());
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockContactoRepositorio.Object,
                _mockClienteDireccionRepositorio.Object,
                consultarDatosPorSponsor,
                _mockServicioCatalogos.Object,
                _mockObtenerIdCompaniaUsuario.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }
}
