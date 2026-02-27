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

    private RepositoriosProductosCliente CrearRepositoriosProductosCliente() => _mockRepositorios.Object;

    private ConsultarProductosClienteCasoDeUso CrearCasoDeUso()
    {
        return new ConsultarProductosClienteCasoDeUso(
            _mockRepositorios.Object,
            _mockServicioCatalogos.Object,
            _mockServicioUsuarios.Object,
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
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                _mockRepositorios.Object,
                null!,
                _mockServicioUsuarios.Object,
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
                _mockServicioUsuarios.Object,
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
                _mockServicioUsuarios.Object,
                _mockServicioDependientes.Object,
                null!,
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
                _mockServicioUsuarios.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagosInstalmentos.Object,
                null!,
                _mockLogger.Object,
                _cache));
        Assert.Equal("consultarInfoClienteCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                _mockRepositorios.Object,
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
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProductosClienteCasoDeUso(
                _mockRepositorios.Object,
                _mockServicioCatalogos.Object,
                _mockServicioUsuarios.Object,
                _mockServicioDependientes.Object,
                _mockServicioPagosInstalmentos.Object,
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

        casoDeUso.InvalidarCacheProductos(numeroIdentificacion);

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

        var ex = Record.Exception(() => casoDeUso.InvalidarCacheProductos());

        Assert.Null(ex);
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
                new() { Id = "1", Nombre = "Plan Test", Activo = true, EstadoAffinity = "Activo" }
            },
            TotalRegistros = 1
        };

        var claveCache = $"productos_cliente_num_{request.NumeroIdentificacion.Trim().ToLowerInvariant()}_activos";
        _cache.Set(claveCache, respuestaCache);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Single(resultado.Productos);
        Assert.Equal("Activo", resultado.Productos[0].EstadoAffinity);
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

    #region EjecutarAsync - Flujo con ventas y productos

    /// <summary>
    /// Ejecuta el flujo completo con una venta: construcción de productos, warning sin documento, guardado en cache.
    /// Aumenta cobertura de ConstruirProductosDesdeVentasAsync, RegistrarWarningDocumentoSiAplica y mapeo a DTO.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConUnaVentaSinDocumentoActivo_DeberiaRetornarUnProductoYRegistrarWarning()
    {
        var idCliente = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var venta = new Venta
        {
            IdVentas = idVenta,
            IdCompania = idCompania,
            IdClienteTipoContratante = idCliente,
            IdClienteTipoTitular = idCliente,
            IdPlan = 100,
            Monto = 50.50m,
            IdCatPeriodicidadPago = "MENSUAL",
            IdCatEstado = "VIGENTE",
            FechaVenta = null,
            EstadoAffinity = "Activo"
        };
        venta.MarcarCreacion("test");

        var mockVentaRepositorio = new Mock<IVentaRepositorio>();
        mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });

        var mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());

        var repositorios = new RepositoriosProductosCliente(
            mockVentaRepositorio.Object,
            mockDocumentoRepositorio.Object,
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IClienteRepositorio>().Object);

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
                DatosGenerales = new DatosGeneralesDto { IdProvincia = "PICH", IdCiudad = "UIO" }
            });
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        _mockServicioUsuarios
            .Setup(s => s.ObtenerIdAffinityPorCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, false));
        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanesCompletosAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());

        var request = new ConsultarProductosClienteRequest { IdCliente = idCliente, SoloActivos = false };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Single(resultado.Productos);
        Assert.Equal(idVenta.ToString(), resultado.Productos[0].Id);
        Assert.StartsWith("Plan ", resultado.Productos[0].Nombre);
        Assert.Equal("Activo", resultado.Productos[0].EstadoAffinity);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("No se encontró documento activo")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
        _mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("Productos guardados en cache")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    /// <summary>
    /// Con una venta y documento sin número de certificado se registra warning y no se llaman dependientes.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentaYDocumentoSinNumeroCertificado_DeberiaRegistrarWarningYRetornarProducto()
    {
        var idCliente = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var venta = new Venta
        {
            IdVentas = idVenta,
            IdCompania = idCompania,
            IdClienteTipoContratante = idCliente,
            IdClienteTipoTitular = idCliente,
            IdPlan = 200,
            Monto = 100m,
            IdCatPeriodicidadPago = "ANUAL",
            IdCatEstado = "COMPLETADO",
            EstadoAffinity = "Vigente"
        };
        venta.MarcarCreacion("test");

        var docSinCertificado = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVenta,
            NumeroCertificado = null,
            IdCatTipoDocumento = "DIG"
        };
        docSinCertificado.MarcarCreacion("test");

        var mockVentaRepositorio = new Mock<IVentaRepositorio>();
        mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });

        var mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { docSinCertificado });

        var repositorios = new RepositoriosProductosCliente(
            mockVentaRepositorio.Object,
            mockDocumentoRepositorio.Object,
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IClienteRepositorio>().Object);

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
                DatosGenerales = new DatosGeneralesDto { IdProvincia = "PICH", IdCiudad = "UIO" }
            });
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);
        _mockServicioUsuarios
            .Setup(s => s.ObtenerIdAffinityPorCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, false));
        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanesCompletosAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, PlanCompletoInfo>());

        var request = new ConsultarProductosClienteRequest { IdCliente = idCliente, SoloActivos = false };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Productos);
        Assert.Equal(string.Empty, resultado.Productos[0].Certificado);
        Assert.Equal("Vigente", resultado.Productos[0].EstadoAffinity);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("sin número de certificado")),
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
    public async Task EjecutarAsync_ConSoloActivosTrue_DeberiaPasarSoloVentasActivasTrueAlRepositorio()
    {
        var idCliente = Guid.NewGuid();
        var request = new ConsultarProductosClienteRequest
        {
            IdCliente = idCliente,
            SoloActivos = true
        };

        var mockVentaRepositorio = new Mock<IVentaRepositorio>();
        mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var repositorios = new RepositoriosProductosCliente(
            mockVentaRepositorio.Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IClienteRepositorio>().Object);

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
                DatosGenerales = new DatosGeneralesDto { IdProvincia = "PICH", IdCiudad = "UIO" }
            });
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        await casoDeUso.EjecutarAsync(request);

        mockVentaRepositorio.Verify(
            r => r.ConsultarTodosAsync(
                It.Is<ConsultarVentasFiltros>(f => f.IdCliente == idCliente && f.SoloVentasActivas),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Cuando SoloActivos es false, el caso de uso debe pedir al repositorio ventas activas e inactivas (SoloVentasActivas = false).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConSoloActivosFalse_DeberiaPasarSoloVentasActivasFalseAlRepositorio()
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

        var repositorios = new RepositoriosProductosCliente(
            mockVentaRepositorio.Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IClienteRepositorio>().Object);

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
                DatosGenerales = new DatosGeneralesDto { IdProvincia = "PICH", IdCiudad = "UIO" }
            });
        _mockServicioCatalogos
            .Setup(s => s.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        await casoDeUso.EjecutarAsync(request);

        mockVentaRepositorio.Verify(
            r => r.ConsultarTodosAsync(
                It.Is<ConsultarVentasFiltros>(f => f.IdCliente == idCliente && !f.SoloVentasActivas),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion
}
