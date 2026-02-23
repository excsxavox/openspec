using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios.Dependencias;

/// <summary>
/// Pruebas unitarias para <see cref="DependenciasAdicionalesEnriquecerCertificado"/>.
/// </summary>
public class DependenciasAdicionalesEnriquecerCertificadoPruebasUnitarias
{
    private readonly Mock<IRepositorioFactory> _mockRepositorioFactory;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IInmuebleRepositorio> _mockInmuebleRepositorio;

    public DependenciasAdicionalesEnriquecerCertificadoPruebasUnitarias()
    {
        _mockRepositorioFactory = new Mock<IRepositorioFactory>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockInmuebleRepositorio = new Mock<IInmuebleRepositorio>();
    }

    private static DependenciasAdicionalesEnriquecerCertificado CrearSut(
        IRepositorioFactory repositorioFactory,
        IContactoRepositorio contactoRepositorio,
        IClienteRepositorio clienteRepositorio,
        IServicioCatalogos servicioCatalogos,
        IServicioUsuarios servicioUsuarios,
        IInmuebleRepositorio inmuebleRepositorio)
    {
        return new DependenciasAdicionalesEnriquecerCertificado(
            repositorioFactory,
            contactoRepositorio,
            clienteRepositorio,
            servicioCatalogos,
            servicioUsuarios,
            inmuebleRepositorio);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseYExponerPropiedades()
    {
        var sut = CrearSut(
            _mockRepositorioFactory.Object,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
            _mockInmuebleRepositorio.Object);

        Assert.NotNull(sut.RepositorioFactory);
        Assert.NotNull(sut.ContactoRepositorio);
        Assert.NotNull(sut.ClienteRepositorio);
        Assert.NotNull(sut.ServicioCatalogos);
        Assert.NotNull(sut.ServicioUsuarios);
        Assert.NotNull(sut.InmuebleRepositorio);
        Assert.Same(_mockRepositorioFactory.Object, sut.RepositorioFactory);
        Assert.Same(_mockContactoRepositorio.Object, sut.ContactoRepositorio);
        Assert.Same(_mockClienteRepositorio.Object, sut.ClienteRepositorio);
        Assert.Same(_mockServicioCatalogos.Object, sut.ServicioCatalogos);
        Assert.Same(_mockServicioUsuarios.Object, sut.ServicioUsuarios);
        Assert.Same(_mockInmuebleRepositorio.Object, sut.InmuebleRepositorio);
    }

    [Fact]
    public void Constructor_ConRepositorioFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearSut(
                null!,
                _mockContactoRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockInmuebleRepositorio.Object));
        Assert.Equal("repositorioFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearSut(
                _mockRepositorioFactory.Object,
                null!,
                _mockClienteRepositorio.Object,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockInmuebleRepositorio.Object));
        Assert.Equal("contactoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearSut(
                _mockRepositorioFactory.Object,
                _mockContactoRepositorio.Object,
                null!,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockInmuebleRepositorio.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearSut(
                _mockRepositorioFactory.Object,
                _mockContactoRepositorio.Object,
                _mockClienteRepositorio.Object,
                null!,
                _mockServicioUsuarios.Object,
                _mockInmuebleRepositorio.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioUsuariosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearSut(
                _mockRepositorioFactory.Object,
                _mockContactoRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockServicioCatalogos.Object,
                null!,
                _mockInmuebleRepositorio.Object));
        Assert.Equal("servicioUsuarios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConInmuebleRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearSut(
                _mockRepositorioFactory.Object,
                _mockContactoRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                null!));
        Assert.Equal("inmuebleRepositorio", ex.ParamName);
    }
}
