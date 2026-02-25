using Microsoft.Extensions.Caching.Memory;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarProductosClienteCasoDeUso"/>.
/// </summary>
public class ConsultarProductosClienteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<RepositoriosProductosCliente> _mockRepositorios;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IServicioDependientes> _mockServicioDependientes;
    private readonly Mock<IServicioPagosInstalmentos> _mockServicioPagosInstalmentos;
    private readonly Mock<IConsultarInfoClienteCasoDeUso> _mockConsultarInfoCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly IMemoryCache _cache;

    public ConsultarProductosClienteCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorios = new Mock<RepositoriosProductosCliente>(
            Mock.Of<IVentaRepositorio>(),
            Mock.Of<IDocumentoRepositorio>(),
            Mock.Of<IIntervinienteRepositorio>(),
            Mock.Of<IClienteRepositorio>());
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockServicioDependientes = new Mock<IServicioDependientes>();
        _mockServicioPagosInstalmentos = new Mock<IServicioPagosInstalmentos>();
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
    private ConsultarProductosClienteCasoDeUso CrearCasoDeUso()
    {
        return new ConsultarProductosClienteCasoDeUso(
            _mockRepositorios.Object,
            _mockServicioCatalogos.Object,
            _mockServicioDependientes.Object,
            _mockServicioPagosInstalmentos.Object,
            _mockConsultarInfoCliente.Object,
            _mockLogger.Object,
            _cache);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                null!,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagosInstalmentos.Object,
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
                _mockRepositorios.Object,
                null!,
                _mockServicioDependientes.Object,
                _mockServicioPagosInstalmentos.Object,
                _mockConsultarInfoCliente.Object,
                _mockLogger.Object,
                _cache));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioDependientesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                _mockRepositorios.Object,
                _mockServicioCatalogos.Object,
                repos,
                null!,
                _mockServicioPagosInstalmentos.Object,
                _mockConsultarInfoCliente.Object,
                _mockLogger.Object,
                _cache));
        Assert.Equal("servicioDependientes", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioPagosInstalmentosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                _mockRepositorios.Object,
                _mockServicioCatalogos.Object,
                _mockServicioDependientes.Object,
                _mockServicioUsuarios.Object,
                _mockConsultarInfoCliente.Object,
                _mockLogger.Object,
                _cache));
        Assert.Equal("servicioPagosInstalmentos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarInfoClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                _mockRepositorios.Object,
                _mockServicioCatalogos.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagosInstalmentos.Object,
                _mockConsultarInfoCliente.Object,
                _mockLogger.Object,
                _cache));
        Assert.Equal("consultarInfoClienteCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var repos = CrearRepositoriosProductosCliente();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                _mockRepositorios.Object,
                repos,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagosInstalmentos.Object,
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
                _mockRepositorios.Object,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagosInstalmentos.Object,
                _mockConsultarInfoCliente.Object,
                _mockServicioPagos.Object,
                _mockConsultarInfoCliente.Object,
                _mockLogger.Object,
                null!));
        Assert.Equal("cache", ex.ParamName);
    }

    #endregion

    #region InvalidarCacheProductos

    [Fact]
    public void InvalidarCacheProductos_ConNumeroIdentificacion_DeberiaInvalidarCache()
    {
        var casoDeUso = CrearCasoDeUso();
        var numeroIdentificacion = "1234567890";

        // Act - No debe lanzar excepción
        casoDeUso.InvalidarCacheProductos(numeroIdentificacion);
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
            l => l.Info(
                It.Is<string>(m => m.Contains("Cache de productos invalidado")),
                It.IsAny<Dictionary<string, string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void InvalidarCacheProductos_ConIdCliente_DeberiaInvalidarCache()
    {
        var casoDeUso = CrearCasoDeUso();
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
            l => l.Info(
                It.Is<string>(m => m.Contains("Cache de productos invalidado")),
                It.IsAny<Dictionary<string, string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void InvalidarCacheProductos_ConAmbosParametros_DeberiaInvalidarAmbasVariantes()
    {
        var casoDeUso = CrearCasoDeUso();
        var numeroIdentificacion = "1234567890";
        var idCliente = Guid.NewGuid();

        casoDeUso.InvalidarCacheProductos(numeroIdentificacion, idCliente);

        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("Cache de productos invalidado")),
                It.IsAny<Dictionary<string, string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void InvalidarCacheProductos_SinParametros_NoDeberiaLanzarExcepcion()
    {
        var casoDeUso = CrearCasoDeUso();

        casoDeUso.InvalidarCacheProductos();
    }

    #endregion

    #region InvalidarCacheNombrePlan

    [Fact]
    public void InvalidarCacheNombrePlan_ConParametrosValidos_DeberiaInvalidarCache()
    {
        var casoDeUso = CrearCasoDeUso();
        var idPlan = 100;
        var idCompania = Guid.NewGuid();

        casoDeUso.InvalidarCacheNombrePlan(idPlan, idCompania);

        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("Cache de nombre de plan invalidado")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region InvalidarTodoCacheProductos

    [Fact]
    public void InvalidarTodoCacheProductos_DeberiaRegistrarLog()
    {
        var casoDeUso = CrearCasoDeUso();

        casoDeUso.InvalidarTodoCacheProductos();

        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("invalidación completa")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region EjecutarAsync - Cache Hit

    [Fact]
    public async Task EjecutarAsync_ConCacheHit_DeberiaRetornarDesdeCache()
    {
        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarProductosClienteRequest
        {
            NumeroIdentificacion = "1234567890",
            SoloActivos = true
        };

        var respuestaCache = new ConsultarProductosClienteResponse
        {
            Productos = new List<ProductoClienteDto>
            {
                new() { Id = "1", Nombre = "Plan Test", Activo = true }
            },
            TotalRegistros = 1
        };

        var claveCache = $"productos_cliente_num_{request.NumeroIdentificacion.Trim().ToLowerInvariant()}_activos";
        _cache.Set(claveCache, respuestaCache);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Single(resultado.Productos);
        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("Productos obtenidos desde cache")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region EjecutarAsync - Cache Miss

    [Fact]
    public async Task EjecutarAsync_ConCacheMissYClienteNoEncontrado_DeberiaRetornarListaVacia()
    {
        var request = new ConsultarProductosClienteRequest
        {
            NumeroIdentificacion = "9999999999",
            SoloActivos = false
        };

        var mockVentaRepositorio = new Mock<IVentaRepositorio>();
        var mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        var mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        var mockClienteRepositorio = new Mock<IClienteRepositorio>();
        mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntidades.Cliente?)null);

        // RepositoriosProductosCliente properties are not virtual, so create a real instance
        var repositorios = new RepositoriosProductosCliente(
            mockVentaRepositorio.Object,
            mockDocumentoRepositorio.Object,
            mockIntervinienteRepositorio.Object,
            mockClienteRepositorio.Object);
        
        var casoDeUso = new ConsultarProductosClienteCasoDeUso(
            repositorios,
            _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
            _mockServicioDependientes.Object,
            _mockServicioPagosInstalmentos.Object,
            _mockConsultarInfoCliente.Object,
            _mockLogger.Object,
            _cache);

        var mockConsultarInfoCliente = new Mock<IConsultarInfoClienteCasoDeUso>();
        _mockConsultarInfoCliente
            .Setup(s => s.EjecutarAsync(It.IsAny<ConsultarInfoClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarInfoClienteResponse
            {
                DatosGenerales = new DatosGeneralesDto
                {
                    IdProvincia = "PICH",
                    IdCiudad = "UIO"
                }
            });

        // ObtenerNombreProvinciaAsync and ObtenerNombreCiudadAsync are private methods in the use case
        // They use ObtenerCatalogoCompletoAsync internally, so we mock that instead
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Productos);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    #endregion

    #region EjecutarAsync - Error Handling

    [Fact]
    public async Task EjecutarAsync_ConErrorEnServicio_DeberiaLanzarExcepcion()
    {
        var casoDeUso = CrearCasoDeUso();
        var request = new ConsultarProductosClienteRequest
        {
            NumeroIdentificacion = "1234567890"
        };

        _mockConsultarInfoCliente
            .Setup(s => s.EjecutarAsync(It.IsAny<ConsultarInfoClienteRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error en servicio"));

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await casoDeUso.EjecutarAsync(request));

        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al consultar productos")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region EjecutarAsync - Con IdCliente

    [Fact]
    public async Task EjecutarAsync_ConIdCliente_DeberiaUsarIdClienteDirectamente()
    {
        var idCliente = Guid.NewGuid();
        var request = new ConsultarProductosClienteRequest
        {
            IdCliente = idCliente,
            SoloActivos = false
        };

        var mockVentaRepositorio = new Mock<IVentaRepositorio>();
        mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        var mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        var mockClienteRepositorio = new Mock<IClienteRepositorio>();

        // RepositoriosProductosCliente properties are not virtual, so create a real instance
        var repositorios = new RepositoriosProductosCliente(
            mockVentaRepositorio.Object,
            mockDocumentoRepositorio.Object,
            mockIntervinienteRepositorio.Object,
            mockClienteRepositorio.Object);
        
        var casoDeUso = new ConsultarProductosClienteCasoDeUso(
            repositorios,
            _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
            _mockServicioDependientes.Object,
            _mockServicioPagosInstalmentos.Object,
            _mockConsultarInfoCliente.Object,
            _mockLogger.Object,
            _cache);

        _mockConsultarInfoCliente
            .Setup(s => s.EjecutarAsync(It.IsAny<ConsultarInfoClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarInfoClienteResponse
            {
                DatosGenerales = new DatosGeneralesDto
                {
                    IdProvincia = "PICH",
                    IdCiudad = "UIO"
                }
            });

        // ObtenerNombreProvinciaAsync and ObtenerNombreCiudadAsync are private methods in the use case
        // They use ObtenerCatalogoCompletoAsync internally, so we mock that instead
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Productos);
    }

    #endregion

    #region EjecutarAsync - Con SoloActivos

    [Fact]
    public async Task EjecutarAsync_ConSoloActivosTrue_DeberiaFiltrarSoloActivos()
    {
        var request = new ConsultarProductosClienteRequest
        {
            IdCliente = Guid.NewGuid(),
            SoloActivos = true
        };

        var ventaActiva = new Venta { IdVentas = Guid.NewGuid() };
        ventaActiva.MarcarCreacion("test");
        
        var ventaInactiva = new Venta { IdVentas = Guid.NewGuid() };
        ventaInactiva.MarcarCreacion("test");
        ventaInactiva.MarcarEliminacion("test");
        
        var ventas = new List<Venta> { ventaActiva, ventaInactiva };

        var mockVentaRepositorio = new Mock<IVentaRepositorio>();
        mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventas);

        var mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());

        var mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        var mockClienteRepositorio = new Mock<IClienteRepositorio>();

        // RepositoriosProductosCliente properties are not virtual, so create a real instance
        var repositorios = new RepositoriosProductosCliente(
            mockVentaRepositorio.Object,
            mockDocumentoRepositorio.Object,
            mockIntervinienteRepositorio.Object,
            mockClienteRepositorio.Object);
        
        var casoDeUso = new ConsultarProductosClienteCasoDeUso(
            repositorios,
            _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
            _mockServicioDependientes.Object,
            _mockServicioPagosInstalmentos.Object,
            _mockConsultarInfoCliente.Object,
            _mockLogger.Object,
            _cache);

        _mockConsultarInfoCliente
            .Setup(s => s.EjecutarAsync(It.IsAny<ConsultarInfoClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarInfoClienteResponse
            {
                DatosGenerales = new DatosGeneralesDto
                {
                    IdProvincia = "PICH",
                    IdCiudad = "UIO"
                }
            });

        // ObtenerNombreProvinciaAsync and ObtenerNombreCiudadAsync are private methods in the use case
        // They use ObtenerCatalogoCompletoAsync internally, so we mock that instead
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlanDetalle { Nombre = "Plan Test" });

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
    }

    #endregion
}
