using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;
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
    }

    private static RepositoriosInfoCliente CrearRepositorios(
        IIntervinienteRepositorio interviniente,
        IClienteRepositorio cliente,
        IContactoRepositorio contacto,
        IClienteDireccionRepositorio clienteDireccion) =>
        new RepositoriosInfoCliente(interviniente, cliente, contacto, clienteDireccion);

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var consultarDatosPorSponsor = new ConsultarDatosClientePorSponsorCasoDeUso(
            Mock.Of<IVentaRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            Mock.Of<IServicioCompania>(),
            Mock.Of<IServicioCatalogos>());
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                null!,
                consultarDatosPorSponsor,
                new Mock<IServicioCatalogos>().Object,
                new Mock<IObtenerIdCompaniaUsuarioPort>().Object,
                new Mock<ILoggerPort>().Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarDatosPorSponsorNull_DeberiaLanzarArgumentNullException()
    {
        var repositorios = CrearRepositorios(
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockClienteDireccionRepositorio.Object);
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                repositorios,
                null!,
                _mockServicioCatalogos.Object,
                _mockObtenerIdCompaniaUsuario.Object,
                _mockLogger.Object));
        Assert.Equal("consultarDatosClientePorSponsorCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var consultarDatosPorSponsor = new ConsultarDatosClientePorSponsorCasoDeUso(
            Mock.Of<IVentaRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            Mock.Of<IServicioCompania>(),
            Mock.Of<IServicioCatalogos>());
        var repositorios = CrearRepositorios(
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockClienteDireccionRepositorio.Object);
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                repositorios,
                consultarDatosPorSponsor,
                null!,
                _mockObtenerIdCompaniaUsuario.Object,
                _mockLogger.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var consultarDatosPorSponsor = new ConsultarDatosClientePorSponsorCasoDeUso(
            Mock.Of<IVentaRepositorio>(),
            Mock.Of<IClienteRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IContactoRepositorio>(),
            Mock.Of<IServicioCompania>(),
            Mock.Of<IServicioCatalogos>());
        var repositorios = CrearRepositorios(
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockClienteDireccionRepositorio.Object);
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarInfoClienteCasoDeUso(
                repositorios,
                consultarDatosPorSponsor,
                _mockServicioCatalogos.Object,
                _mockObtenerIdCompaniaUsuario.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }
}
