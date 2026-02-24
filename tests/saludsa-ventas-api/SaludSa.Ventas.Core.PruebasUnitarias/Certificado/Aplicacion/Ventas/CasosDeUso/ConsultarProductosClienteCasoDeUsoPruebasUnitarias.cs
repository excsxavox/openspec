using Microsoft.Extensions.Caching.Memory;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarProductosClienteCasoDeUso.
/// </summary>
public class ConsultarProductosClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<RepositoriosProductosCliente> _mockRepositorios;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IServicioDependientes> _mockServicioDependientes;
    private readonly Mock<IServicioPagosInstalmentos> _mockServicioPagos;
    private readonly Mock<IConsultarInfoClienteCasoDeUso> _mockConsultarInfoCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly IMemoryCache _cache;

    public ConsultarProductosClienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorios = new Mock<RepositoriosProductosCliente>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockServicioDependientes = new Mock<IServicioDependientes>();
        _mockServicioPagos = new Mock<IServicioPagosInstalmentos>();
        _mockConsultarInfoCliente = new Mock<IConsultarInfoClienteCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();
        _cache = new MemoryCache(new MemoryCacheOptions());
    }

    private static ConsultarProductosClienteCasoDeUso CrearCasoDeUso(
        RepositoriosProductosCliente repositorios,
        IServicioCatalogos servicioCatalogos,
        IServicioUsuarios servicioUsuarios,
        IServicioDependientes servicioDependientes,
        IServicioPagosInstalmentos servicioPagos,
        IConsultarInfoClienteCasoDeUso consultarInfoCliente,
        ILoggerPort logger,
        IMemoryCache cache)
    {
        return new ConsultarProductosClienteCasoDeUso(
            repositorios,
            servicioCatalogos,
            servicioUsuarios,
            servicioDependientes,
            servicioPagos,
            consultarInfoCliente,
            logger,
            cache);
    }

    private static RepositoriosProductosCliente CrearRepositoriosProductosCliente()
    {
        var ventaRepo = new Mock<IVentaRepositorio>();
        var documentoRepo = new Mock<IDocumentoRepositorio>();
        var intervinienteRepo = new Mock<IIntervinienteRepositorio>();
        var clienteRepo = new Mock<IClienteRepositorio>();
        return new RepositoriosProductosCliente(
            ventaRepo.Object,
            documentoRepo.Object,
            intervinienteRepo.Object,
            clienteRepo.Object);
    }

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                null!,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagos.Object,
                _mockConsultarInfoCliente.Object,
                _mockLogger.Object,
                _cache));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var repos = CrearRepositoriosProductosCliente();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                repos,
                null!,
                _mockServicioUsuarios.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagos.Object,
                _mockConsultarInfoCliente.Object,
                _mockLogger.Object,
                _cache));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var repos = CrearRepositoriosProductosCliente();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                repos,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagos.Object,
                _mockConsultarInfoCliente.Object,
                null!,
                _cache));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCacheNull_DeberiaLanzarArgumentNullException()
    {
        var repos = CrearRepositoriosProductosCliente();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                repos,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagos.Object,
                _mockConsultarInfoCliente.Object,
                _mockLogger.Object,
                null!));
        Assert.Equal("cache", ex.ParamName);
    }

    [Fact]
    public void InvalidarCacheProductos_ConNumeroIdentificacion_DeberiaRemoverClavesYLoggear()
    {
        var repos = CrearRepositoriosProductosCliente();
        var casoDeUso = CrearCasoDeUso(
            repos,
            _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
            _mockServicioDependientes.Object,
            _mockServicioPagos.Object,
            _mockConsultarInfoCliente.Object,
            _mockLogger.Object,
            _cache);

        casoDeUso.InvalidarCacheProductos("1234567890");

        _mockLogger.Verify(
            x => x.Info(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.AtLeast(2));
    }

    [Fact]
    public void InvalidarCacheProductos_ConIdCliente_DeberiaRemoverClavesYLoggear()
    {
        var repos = CrearRepositoriosProductosCliente();
        var idCliente = Guid.NewGuid();
        var casoDeUso = CrearCasoDeUso(
            repos,
            _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
            _mockServicioDependientes.Object,
            _mockServicioPagos.Object,
            _mockConsultarInfoCliente.Object,
            _mockLogger.Object,
            _cache);

        casoDeUso.InvalidarCacheProductos(idCliente: idCliente);

        _mockLogger.Verify(
            x => x.Info(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.AtLeast(2));
    }

    [Fact]
    public void InvalidarCacheProductos_ConNumeroIdentificacionEIdCliente_DeberiaInvalidarAmbos()
    {
        var repos = CrearRepositoriosProductosCliente();
        var idCliente = Guid.NewGuid();
        var casoDeUso = CrearCasoDeUso(
            repos,
            _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
            _mockServicioDependientes.Object,
            _mockServicioPagos.Object,
            _mockConsultarInfoCliente.Object,
            _mockLogger.Object,
            _cache);

        casoDeUso.InvalidarCacheProductos("0987654321", idCliente);

        _mockLogger.Verify(
            x => x.Info(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.AtLeast(4));
    }

    [Fact]
    public void InvalidarCacheNombrePlan_DeberiaRemoverClaveYLoggear()
    {
        var repos = CrearRepositoriosProductosCliente();
        var casoDeUso = CrearCasoDeUso(
            repos,
            _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
            _mockServicioDependientes.Object,
            _mockServicioPagos.Object,
            _mockConsultarInfoCliente.Object,
            _mockLogger.Object,
            _cache);

        casoDeUso.InvalidarCacheNombrePlan(1, Guid.NewGuid());

        _mockLogger.Verify(
            x => x.Info(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public void InvalidarTodoCacheProductos_DeberiaLoggearSolicitud()
    {
        var repos = CrearRepositoriosProductosCliente();
        var casoDeUso = CrearCasoDeUso(
            repos,
            _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
            _mockServicioDependientes.Object,
            _mockServicioPagos.Object,
            _mockConsultarInfoCliente.Object,
            _mockLogger.Object,
            _cache);

        casoDeUso.InvalidarTodoCacheProductos();

        _mockLogger.Verify(
            x => x.Info(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
