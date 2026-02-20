using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para EnriquecerCertificadoRequestDesdeVentaCasoDeUso.
/// Caso de uso complejo con muchas dependencias (servicios, repositorios, factory).
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDependenciasRepositoriosCertificado> _mockRepositorios;
    private readonly Mock<IDependenciasServiciosObtencionDatos> _mockServiciosObtencion;
    private readonly Mock<IRegistroAffinityServicio> _mockRegistroAffinity;
    private readonly Mock<IConstruccionRequestServicio> _mockConstruccionRequest;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IDependenciasAdicionalesEnriquecerCertificado> _mockDependenciasAdicionales;
    private readonly Mock<IVentasUnidadTrabajo> _mockUnidadTrabajo;
    private readonly Mock<IObtenerDatosAdicionalesFactory> _mockFactory;

    /// <summary>
    /// Inicializa los mocks para cada prueba
    /// </summary>
    public EnriquecerCertificadoRequestDesdeVentaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorios = new Mock<IDependenciasRepositoriosCertificado>();
        _mockServiciosObtencion = new Mock<IDependenciasServiciosObtencionDatos>();
        _mockRegistroAffinity = new Mock<IRegistroAffinityServicio>();
        _mockConstruccionRequest = new Mock<IConstruccionRequestServicio>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockDependenciasAdicionales = new Mock<IDependenciasAdicionalesEnriquecerCertificado>();
        _mockUnidadTrabajo = new Mock<IVentasUnidadTrabajo>();
        _mockFactory = new Mock<IObtenerDatosAdicionalesFactory>();
    }

    /// <summary>
    /// Crea una instancia del caso de uso con todos los mocks
    /// </summary>
    private EnriquecerCertificadoRequestDesdeVentaCasoDeUso CrearCasoDeUso()
    {
        return new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
            _mockRepositorios.Object,
            _mockServiciosObtencion.Object,
            _mockRegistroAffinity.Object,
            _mockConstruccionRequest.Object,
            _mockLogger.Object,
            _mockDependenciasAdicionales.Object,
            _mockUnidadTrabajo.Object,
            _mockFactory.Object);
    }

    #region Constructor null checks

    /// <summary>
    /// Verifica que lance excepción cuando repositorios es null
    /// </summary>
    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                null!, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object, _mockFactory.Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando serviciosObtencionDatos es null
    /// </summary>
    [Fact]
    public void Constructor_ConServiciosObtencionDatosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                _mockRepositorios.Object, null!, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object, _mockFactory.Object));
        Assert.Equal("serviciosObtencionDatos", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando registroAffinityServicio es null
    /// </summary>
    [Fact]
    public void Constructor_ConRegistroAffinityNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, null!,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object, _mockFactory.Object));
        Assert.Equal("registroAffinityServicio", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando construccionRequestServicio es null
    /// </summary>
    [Fact]
    public void Constructor_ConConstruccionRequestNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                null!, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object, _mockFactory.Object));
        Assert.Equal("construccionRequestServicio", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando loggerEventGrid es null
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, null!,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object, _mockFactory.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando dependenciasAdicionales es null
    /// </summary>
    [Fact]
    public void Constructor_ConDependenciasAdicionalesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                null!, _mockUnidadTrabajo.Object, _mockFactory.Object));
        Assert.Equal("dependenciasAdicionales", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando unidadTrabajo es null
    /// </summary>
    [Fact]
    public void Constructor_ConUnidadTrabajoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, null!, _mockFactory.Object));
        Assert.Equal("unidadTrabajo", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando obtenerDatosAdicionalesFactory es null
    /// </summary>
    [Fact]
    public void Constructor_ConFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object, null!));
        Assert.Equal("obtenerDatosAdicionalesFactory", ex.ParamName);
    }

    #endregion

    #region EnriquecerDesdeVentaAsync - Flujo exitoso

    /// <summary>
    /// Verifica que el flujo completo de enriquecimiento funcione correctamente
    /// </summary>
    [Fact]
    public async Task EnriquecerDesdeVentaAsync_Exitoso_DeberiaRetornarRequestEnriquecido()
    {
        var casoDeUso = CrearCasoDeUso();
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idClienteTitular = Guid.NewGuid();
        var idClienteContratante = idClienteTitular;
        var idIntervinienteFacturacion = Guid.NewGuid();

        var request = new GenerarCertificadoDesdeVentaRequest(idVentas);

        var venta = new Venta
        {
            IdVentas = idVentas,
            IdCompania = idCompania,
            IdClienteTipoTitular = idClienteTitular,
            IdClienteTipoContratante = idClienteContratante,
            IdIntervinienteTipoFacturacion = idIntervinienteFacturacion,
            IdGrupoProducto = 1,
            IdProducto = 1,
            IdPlan = 100
        };

        var datosTitular = new DatosCliente
        {
            Nombres = "Juan",
            Apellidos = "Pérez",
            NombresCompletos = "Juan Pérez",
            NumeroIdentificacion = "1234567890",
            TipoIdentificacion = "CEDULA"
        };

        var intervinienteFacturacion = CrearInterviniente(idIntervinienteFacturacion, idCompania);

        var datosAdicionales = new DatosAdicionalesCertificado(
            DatosContratante: null,
            AseguradoNombresCompletos: "Juan Pérez",
            AseguradoEmail: "juan@test.com",
            AseguradoTelefono: "0991234567",
            AseguradoCiudad: "Quito",
            AseguradoIdentificacion: "1234567890",
            SolicitanteDireccion: "Calle Test",
            SolicitanteEmail: "juan@test.com");

        var expectedResponse = new GenerarCertificadoRequest(
            idEmpresa: 42,
            idTipoCliente: ValoresAdicionales.IdTipoClienteMismoContratanteTitular,
            idPlan: 100,
            idTipoPago: 1,
            IdGrupoProducto: 1);

        ConfigurarMocksParaFlujoCompleto(
            request, venta, datosTitular, intervinienteFacturacion,
            datosAdicionales, expectedResponse);

        var resultado = await casoDeUso.EnriquecerDesdeVentaAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(expectedResponse.idEmpresa, resultado.idEmpresa);
    }

    #endregion

    #region EnriquecerDesdeVentaAsync - IdEmpresa null

    /// <summary>
    /// Verifica que lance InvalidOperationException cuando idEmpresa es null
    /// </summary>
    [Fact]
    public async Task EnriquecerDesdeVentaAsync_ConIdEmpresaNull_DeberiaLanzarInvalidOperationException()
    {
        var casoDeUso = CrearCasoDeUso();
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();

        var request = new GenerarCertificadoDesdeVentaRequest(idVentas);

        var venta = new Venta
        {
            IdVentas = idVentas,
            IdCompania = idCompania,
            IdClienteTipoTitular = Guid.NewGuid(),
            IdClienteTipoContratante = Guid.NewGuid(),
            IdIntervinienteTipoFacturacion = Guid.NewGuid(),
            IdGrupoProducto = 1,
            IdPlan = 100
        };

        var datosTitular = new DatosCliente { Nombres = "Test" };

        var mockObtencionVenta = new Mock<IObtencionDatosVentaServicio>();
        mockObtencionVenta
            .Setup(s => s.ObtenerVentaAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var mockObtencionEmpresa = new Mock<IObtencionDatosEmpresaServicio>();
        mockObtencionEmpresa
            .Setup(s => s.ObtenerIdEmpresaDesdeCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);

        var mockObtencionCliente = new Mock<IObtencionDatosClienteServicio>();
        mockObtencionCliente
            .Setup(s => s.ObtenerDatosClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosTitular);

        var mockIntervinienteRepo = new Mock<IIntervinienteRepositorio>();
        mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        var mockObtencionPlan = new Mock<IObtencionDatosPlanServicio>();
        mockObtencionPlan
            .Setup(s => s.ObtenerTipoPlanYNombreDesdeCatalogoAsync(
                It.IsAny<long>(), It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "Plan Test"));

        var mockDocumentoRepo = new Mock<IDocumentoRepositorio>();
        mockDocumentoRepo
            .Setup(r => r.ObtenerPorIdVentasAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());

        var mockObtencionMetodosPago = new Mock<IObtencionMetodosPagoServicio>();
        mockObtencionMetodosPago
            .Setup(s => s.ObtenerMetodosPagoAsync(It.IsAny<Venta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());
        mockObtencionMetodosPago
            .Setup(s => s.ExtraerDatosMetodoPagoAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1L, (string?)null, (string?)null, (int?)null));

        _mockServiciosObtencion.Setup(s => s.ObtencionDatosVentaServicio).Returns(mockObtencionVenta.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionDatosEmpresaServicio).Returns(mockObtencionEmpresa.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionDatosClienteServicio).Returns(mockObtencionCliente.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionDatosPlanServicio).Returns(mockObtencionPlan.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionMetodosPagoServicio).Returns(mockObtencionMetodosPago.Object);
        _mockRepositorios.Setup(r => r.IntervinienteRepositorio).Returns(mockIntervinienteRepo.Object);
        _mockRepositorios.Setup(r => r.DocumentoRepositorio).Returns(mockDocumentoRepo.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => casoDeUso.EnriquecerDesdeVentaAsync(request));
    }

    #endregion

    #region CalcularIdTipoCliente

    /// <summary>
    /// Verifica que retorne IdTipoClienteMismoContratanteTitular cuando contratante y titular son iguales
    /// </summary>
    [Fact]
    public async Task EnriquecerDesdeVentaAsync_ContratanteIgualTitular_DeberiaUsarTipoClienteMismo()
    {
        var casoDeUso = CrearCasoDeUso();
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idClienteCompartido = Guid.NewGuid();
        var idIntervinienteFacturacion = Guid.NewGuid();

        var request = new GenerarCertificadoDesdeVentaRequest(idVentas);

        var venta = new Venta
        {
            IdVentas = idVentas,
            IdCompania = idCompania,
            IdClienteTipoTitular = idClienteCompartido,
            IdClienteTipoContratante = idClienteCompartido,
            IdIntervinienteTipoFacturacion = idIntervinienteFacturacion,
            IdGrupoProducto = 1,
            IdPlan = 100
        };

        var datosTitular = new DatosCliente { Nombres = "Juan", Apellidos = "Test" };
        var intervinienteFacturacion = CrearInterviniente(idIntervinienteFacturacion, idCompania);

        var datosAdicionales = new DatosAdicionalesCertificado(
            null, null, null, null, null, null, null, null);

        var expectedResponse = new GenerarCertificadoRequest(
            idEmpresa: 42,
            idTipoCliente: ValoresAdicionales.IdTipoClienteMismoContratanteTitular,
            idPlan: 100,
            idTipoPago: 1,
            IdGrupoProducto: 1);

        ConfigurarMocksParaFlujoCompleto(
            request, venta, datosTitular, intervinienteFacturacion,
            datosAdicionales, expectedResponse);

        var resultado = await casoDeUso.EnriquecerDesdeVentaAsync(request);

        _mockFactory.Verify(
            f => f.ObtenerCasoDeUso(
                It.IsAny<bool>(),
                ValoresAdicionales.IdTipoClienteMismoContratanteTitular),
            Times.Once);
    }

    /// <summary>
    /// Verifica que retorne IdTipoClienteContratanteTitularDiferentes cuando son diferentes
    /// </summary>
    [Fact]
    public async Task EnriquecerDesdeVentaAsync_ContratanteDiferenteTitular_DeberiaUsarTipoClienteDiferente()
    {
        var casoDeUso = CrearCasoDeUso();
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idClienteTitular = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        var idIntervinienteFacturacion = Guid.NewGuid();

        var request = new GenerarCertificadoDesdeVentaRequest(idVentas);

        var venta = new Venta
        {
            IdVentas = idVentas,
            IdCompania = idCompania,
            IdClienteTipoTitular = idClienteTitular,
            IdClienteTipoContratante = idClienteContratante,
            IdIntervinienteTipoFacturacion = idIntervinienteFacturacion,
            IdGrupoProducto = 1,
            IdPlan = 100
        };

        var datosTitular = new DatosCliente { Nombres = "Juan", Apellidos = "Test" };
        var intervinienteFacturacion = CrearInterviniente(idIntervinienteFacturacion, idCompania);

        var datosAdicionales = new DatosAdicionalesCertificado(
            null, null, null, null, null, null, null, null);

        var expectedResponse = new GenerarCertificadoRequest(
            idEmpresa: 42,
            idTipoCliente: ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes,
            idPlan: 100,
            idTipoPago: 1,
            IdGrupoProducto: 1);

        ConfigurarMocksParaFlujoCompleto(
            request, venta, datosTitular, intervinienteFacturacion,
            datosAdicionales, expectedResponse);

        var resultado = await casoDeUso.EnriquecerDesdeVentaAsync(request);

        _mockFactory.Verify(
            f => f.ObtenerCasoDeUso(
                It.IsAny<bool>(),
                ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes),
            Times.Once);
    }

    #endregion

    #region Helpers privados

    /// <summary>
    /// Configura todos los mocks necesarios para un flujo completo de enriquecimiento
    /// </summary>
    private void ConfigurarMocksParaFlujoCompleto(
        GenerarCertificadoDesdeVentaRequest request,
        Venta venta,
        DatosCliente datosTitular,
        Interviniente? intervinienteFacturacion,
        DatosAdicionalesCertificado datosAdicionales,
        GenerarCertificadoRequest expectedResponse)
    {
        var mockObtencionVenta = new Mock<IObtencionDatosVentaServicio>();
        mockObtencionVenta
            .Setup(s => s.ObtenerVentaAsync(request.IdVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var mockObtencionEmpresa = new Mock<IObtencionDatosEmpresaServicio>();
        mockObtencionEmpresa
            .Setup(s => s.ObtenerIdEmpresaDesdeCompaniaAsync(venta.IdCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(42);

        var mockObtencionCliente = new Mock<IObtencionDatosClienteServicio>();
        mockObtencionCliente
            .Setup(s => s.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosTitular);

        var mockIntervinienteRepo = new Mock<IIntervinienteRepositorio>();
        mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(venta.IdIntervinienteTipoFacturacion, It.IsAny<CancellationToken>()))
            .ReturnsAsync(intervinienteFacturacion);

        var mockDocumentoRepo = new Mock<IDocumentoRepositorio>();
        mockDocumentoRepo
            .Setup(r => r.ObtenerPorIdVentasAsync(request.IdVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());

        var mockObtencionMetodosPago = new Mock<IObtencionMetodosPagoServicio>();
        mockObtencionMetodosPago
            .Setup(s => s.ObtenerMetodosPagoAsync(venta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetodoPagoCliente>());
        mockObtencionMetodosPago
            .Setup(s => s.ExtraerDatosMetodoPagoAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1L, (string?)null, (string?)null, (int?)null));

        var mockObtencionPlan = new Mock<IObtencionDatosPlanServicio>();
        mockObtencionPlan
            .Setup(s => s.ObtenerTipoPlanYNombreDesdeCatalogoAsync(
                It.IsAny<long>(), venta.IdGrupoProducto, venta.IdPlan,
                venta.IdVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "Plan Test"));

        var mockServicioCatalogos = new Mock<IServicioCatalogos>();
        mockServicioCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(
                It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PlanDetalle?)null);

        var mockCasoDeUsoAdicionales = new Mock<IObtenerDatosAdicionalesCasoDeUso>();
        mockCasoDeUsoAdicionales
            .Setup(c => c.ObtenerDatosAdicionalesAsync(venta, datosTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosAdicionales);

        _mockServiciosObtencion.Setup(s => s.ObtencionDatosVentaServicio).Returns(mockObtencionVenta.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionDatosEmpresaServicio).Returns(mockObtencionEmpresa.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionDatosClienteServicio).Returns(mockObtencionCliente.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionMetodosPagoServicio).Returns(mockObtencionMetodosPago.Object);
        _mockServiciosObtencion.Setup(s => s.ObtencionDatosPlanServicio).Returns(mockObtencionPlan.Object);

        _mockRepositorios.Setup(r => r.IntervinienteRepositorio).Returns(mockIntervinienteRepo.Object);
        _mockRepositorios.Setup(r => r.DocumentoRepositorio).Returns(mockDocumentoRepo.Object);

        _mockDependenciasAdicionales.Setup(d => d.ServicioCatalogos).Returns(mockServicioCatalogos.Object);

        _mockFactory
            .Setup(f => f.ObtenerCasoDeUso(It.IsAny<bool>(), It.IsAny<long>()))
            .Returns(mockCasoDeUsoAdicionales.Object);

        _mockConstruccionRequest
            .Setup(s => s.ConstruirRequestDesdeVenta(It.IsAny<DatosRequestEnriquecidoDesdeVenta>()))
            .Returns(expectedResponse);
    }

    /// <summary>
    /// Crea un interviniente con los datos especificados
    /// </summary>
    private static Interviniente CrearInterviniente(Guid idIntervinientes, Guid idCompania)
    {
        var datos = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: "Test",
            Apellidos: "User",
            IdCatProvincia: null,
            IdCatCiudad: null,
            Direccion: "Calle Test 123");

        var interviniente = new Interviniente(datos, "test-user");
        var propiedad = typeof(Interviniente).GetProperty(
            "IdIntervinientes",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        var setter = propiedad?.GetSetMethod(nonPublic: true);
        setter?.Invoke(interviniente, new object[] { idIntervinientes });

        return interviniente;
    }

    #endregion
}
