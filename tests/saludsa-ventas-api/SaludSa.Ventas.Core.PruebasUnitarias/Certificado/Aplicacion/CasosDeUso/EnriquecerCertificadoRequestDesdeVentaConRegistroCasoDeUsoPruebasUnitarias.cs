using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso.
/// Caso de uso complejo con múltiples dependencias agrupadas y comunicación vía gRPC.
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDependenciasRepositoriosCertificado> _mockRepositorios;
    private readonly Mock<IDependenciasServiciosObtencionDatos> _mockServiciosObtencion;
    private readonly Mock<IRegistroAffinityServicio> _mockRegistroAffinity;
    private readonly Mock<IConstruccionRequestServicio> _mockConstruccionRequest;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IDependenciasAdicionalesEnriquecerCertificado> _mockDependenciasAdicionales;
    private readonly Mock<IDependenciasServiciosEnriquecimientoCertificado> _mockServiciosEnriquecimiento;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;

    public EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorios = new Mock<IDependenciasRepositoriosCertificado>();
        _mockServiciosObtencion = new Mock<IDependenciasServiciosObtencionDatos>();
        _mockRegistroAffinity = new Mock<IRegistroAffinityServicio>();
        _mockConstruccionRequest = new Mock<IConstruccionRequestServicio>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockDependenciasAdicionales = new Mock<IDependenciasAdicionalesEnriquecerCertificado>();
        _mockServiciosEnriquecimiento = new Mock<IDependenciasServiciosEnriquecimientoCertificado>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
    }

    #region Constructor

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                null!, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object,
                _mockServiciosEnriquecimiento.Object,
                _mockServicioCatalogos.Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServiciosObtencionDatosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, null!, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object,
                _mockServiciosEnriquecimiento.Object,
                _mockServicioCatalogos.Object));
        Assert.Equal("serviciosObtencionDatos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConRegistroAffinityNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, null!,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object,
                _mockServiciosEnriquecimiento.Object,
                _mockServicioCatalogos.Object));
        Assert.Equal("registroAffinityServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConstruccionRequestNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                null!, _mockLogger.Object,
                _mockDependenciasAdicionales.Object,
                _mockServiciosEnriquecimiento.Object,
                _mockServicioCatalogos.Object));
        Assert.Equal("construccionRequestServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, null!,
                _mockDependenciasAdicionales.Object,
                _mockServiciosEnriquecimiento.Object,
                _mockServicioCatalogos.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConDependenciasAdicionalesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                null!,
                _mockServiciosEnriquecimiento.Object,
                _mockServicioCatalogos.Object));
        Assert.Equal("dependenciasAdicionales", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServiciosEnriquecimientoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object,
                null!,
                _mockServicioCatalogos.Object));
        Assert.Equal("serviciosEnriquecimiento", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object,
                _mockServiciosEnriquecimiento.Object,
                null!));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    #endregion

    #region EnriquecerDesdeVentaConRegistroAsync

    private EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso CrearCasoDeUso()
    {
        return new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
            _mockRepositorios.Object,
            _mockServiciosObtencion.Object,
            _mockRegistroAffinity.Object,
            _mockConstruccionRequest.Object,
            _mockLogger.Object,
            _mockDependenciasAdicionales.Object,
            _mockServiciosEnriquecimiento.Object,
            _mockServicioCatalogos.Object);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaConRegistroAsync_ConIdCompaniaDelTokenNull_DeberiaLanzarInvalidOperationException()
    {
        var casoDeUso = CrearCasoDeUso();
        var idVentas = Guid.NewGuid();
        var request = new GenerarCertificadoDesdeVentaRequest(idVentas);

        var venta = new Venta
        {
            IdVentas = idVentas,
            IdClienteTipoTitular = Guid.NewGuid(),
            IdPlan = 100,
            IdGrupoProducto = 1
        };

        var mockObtencionVenta = new Mock<IObtencionDatosVentaServicio>();
        mockObtencionVenta
            .Setup(s => s.ObtenerVentaAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        _mockServiciosObtencion.Setup(s => s.ObtencionDatosVentaServicio).Returns(mockObtencionVenta.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await casoDeUso.EnriquecerDesdeVentaConRegistroAsync(request, null, null));

        Assert.Contains("idCompania del token es requerido", ex.Message);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaConRegistroAsync_ConIdEmpresaNoEncontrado_DeberiaLanzarInvalidOperationException()
    {
        var casoDeUso = CrearCasoDeUso();
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var request = new GenerarCertificadoDesdeVentaRequest(idVentas);

        var venta = new Venta
        {
            IdVentas = idVentas,
            IdClienteTipoTitular = Guid.NewGuid(),
            IdPlan = 100,
            IdGrupoProducto = 1
        };

        var mockObtencionVenta = new Mock<IObtencionDatosVentaServicio>();
        mockObtencionVenta
            .Setup(s => s.ObtenerVentaAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var mockObtencionEmpresa = new Mock<IObtencionDatosEmpresaServicio>();
        mockObtencionEmpresa
            .Setup(s => s.ObtenerIdEmpresaDesdeCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);

        _mockServiciosObtencion.Setup(s => s.ObtencionDatosVentaServicio).Returns(mockObtencionVenta.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionDatosEmpresaServicio).Returns(mockObtencionEmpresa.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await casoDeUso.EnriquecerDesdeVentaConRegistroAsync(request, null, idCompania));

        Assert.Contains("No se pudo obtener el idSponsor", ex.Message);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaConRegistroAsync_ConNombrePlanVacio_DeberiaLanzarInvalidOperationException()
    {
        var casoDeUso = CrearCasoDeUso();
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idEmpresa = 1;
        var request = new GenerarCertificadoDesdeVentaRequest(idVentas);

        var venta = new Venta
        {
            IdVentas = idVentas,
            IdClienteTipoTitular = Guid.NewGuid(),
            IdClienteTipoContratante = Guid.NewGuid(),
            IdPlan = 100,
            IdGrupoProducto = 1
        };

        var datosTitular = new DatosCliente { Nombres = "Test", Apellidos = "User" };

        var mockObtencionVenta = new Mock<IObtencionDatosVentaServicio>();
        mockObtencionVenta
            .Setup(s => s.ObtenerVentaAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var mockObtencionEmpresa = new Mock<IObtencionDatosEmpresaServicio>();
        mockObtencionEmpresa
            .Setup(s => s.ObtenerIdEmpresaDesdeCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(idEmpresa);

        var mockObtencionPlan = new Mock<IObtencionDatosPlanServicio>();
        mockObtencionPlan
            .Setup(s => s.ObtenerTipoPlanYNombreDesdeCatalogoAsync(
                It.IsAny<long>(), It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, (string?)null)); // Nombre plan null

        var mockObtencionCliente = new Mock<IObtencionDatosClienteServicio>();
        mockObtencionCliente
            .Setup(s => s.ObtenerDatosClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosTitular);

        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PlanDetalle?)null);

        // ObtenerDatosParaRegistroAsync is a private method in the use case, not a service
        // It will be called internally and will use the mocked repositories

        _mockRegistroAffinity
            .Setup(s => s.RegistrarEnAffinitySegunTipoAsync(It.IsAny<bool>(), It.IsAny<Venta>(), It.IsAny<DatosRegistroAffinity>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(("CERT001", 123L, (int?)null));

        var mockObtencionAgenciaAsesor = new Mock<IObtencionDatosAgenciaAsesorServicio>();
        mockObtencionAgenciaAsesor
            .Setup(s => s.ObtenerDatosAgenciaAsesorInmuebleAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, null, null));

        var mockObtencionIntervinientes = new Mock<IObtencionDatosIntervinientesServicio>();
        mockObtencionIntervinientes
            .Setup(s => s.ObtenerDatosIntervinientePorClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, null));
        mockObtencionIntervinientes
            .Setup(s => s.ObtenerDatosContactoIntervinientePorClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, null, null));

        var mockObtencionMetodosPago = new Mock<IObtencionMetodosPagoServicio>();
        mockObtencionMetodosPago
            .Setup(s => s.ObtenerMetodosPagoAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());
        mockObtencionMetodosPago
            .Setup(s => s.ExtraerDatosMetodoPagoAsync(It.IsAny<MetodoPagoCliente?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((0L, (string?)null, (string?)null, (int?)null));
        mockObtencionMetodosPago
            .Setup(s => s.ResolverDescripcionTipoCuentaAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var mockRepositorioFactory = new Mock<IRepositorioFactory>();
        var mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        var mockClienteRepositorioFromFactory = new Mock<IClienteRepositorio>();
        mockRepositorioFactory
            .Setup(f => f.CrearIntervinienteRepositorioAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockIntervinienteRepositorio.Object);
        mockRepositorioFactory
            .Setup(f => f.CrearClienteRepositorioAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockClienteRepositorioFromFactory.Object);
        var intervinienteMock = new Interviniente(
            new DatosInterviniente(
                IdCompania: Guid.NewGuid(),
                IdCatTipoIdentificacion: "CEDULA",
                NumeroIdentificacion: "1234567890",
                Nombres: "Test",
                Apellidos: "User",
                IdCatProvincia: "PICH",
                IdCatCiudad: "UIO",
                Direccion: "Test Address"),
            "test");
        mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(intervinienteMock);

        _mockConstruccionRequest
            .Setup(s => s.ConstruirRequestConRegistro(It.IsAny<DatosRequestEnriquecidoConRegistro>()))
            .Returns(new GenerarCertificadoRequest(1, 1, 100, 1, 1));

        var mockVentaRepositorio = new Mock<IVentaRepositorio>();
        mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        _mockServiciosObtencion.Setup(s => s.ObtencionDatosVentaServicio).Returns(mockObtencionVenta.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionDatosEmpresaServicio).Returns(mockObtencionEmpresa.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionDatosPlanServicio).Returns(mockObtencionPlan.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionDatosClienteServicio).Returns(mockObtencionCliente.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionMetodosPagoServicio).Returns(mockObtencionMetodosPago.Object);
        _mockDependenciasAdicionales.Setup(d => d.RepositorioFactory).Returns(mockRepositorioFactory.Object);
        _mockServiciosEnriquecimiento.Setup(s => s.ObtencionDatosAgenciaAsesor).Returns(mockObtencionAgenciaAsesor.Object);
        _mockServiciosEnriquecimiento.Setup(s => s.ObtencionDatosIntervinientes).Returns(mockObtencionIntervinientes.Object);
        _mockRepositorios.Setup(r => r.VentaRepositorio).Returns(mockVentaRepositorio.Object);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await casoDeUso.EnriquecerDesdeVentaConRegistroAsync(request, null, idCompania));

        Assert.Contains("No se pudo obtener el nombre del plan", ex.Message);
    }

    #endregion
}
