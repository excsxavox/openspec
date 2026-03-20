using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using Xunit;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Venta.v1;

/// <summary>
/// Pruebas unitarias para <see cref="FichaClienteControlador"/>.
/// </summary>
public class FichaClienteControladorPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IDependenciasFichaClienteCasosDeUso> _mockCasosDeUso;
    private readonly Mock<IConsultarActividadRecienteCasoDeUso> _mockConsultarActividadReciente;
    private readonly Mock<IConsultarDatosClientePorSponsorCasoDeUso> _mockConsultarDatosClientePorSponsor;
    private readonly Mock<IConsultarProductosClienteCasoDeUso> _mockConsultarProductosCliente;
    private readonly Mock<IConsultarInfoClienteCasoDeUso> _mockConsultarInfoCliente;
    private readonly Mock<IConsultarClientesListadoCasoDeUso> _mockConsultarClientesListado;
    private readonly Mock<IConsultarPagosInstalmentosCasoDeUso> _mockConsultarPagosInstalmentos;
    private readonly Mock<IConsultarSponsorsPorClienteCasoDeUso> _mockConsultarSponsorsPorCliente;
    private readonly Mock<IObtenerFichaVentaClienteCasoDeUso> _mockObtenerFichaVentaCliente;
    private readonly Mock<IConsultarContrapartesFichaCasoDeUso> _mockConsultarContrapartesFicha;
    private readonly Mock<IDependenciasServiciosCustomerSupportFichaCliente> _mockServiciosCustomerSupport;
    private readonly Mock<IServicioIncidentesCustomerSupport> _mockIncidentes;
    private readonly Mock<IServicioControlCalidadCustomerSupport> _mockControlCalidad;
    private readonly Mock<IServicioCitasCustomerSupport> _mockCitas;
    private readonly Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso> _mockObtenerIdContratoAffinity;
    private readonly Mock<IServicioDependientes> _mockServicioDependientes;
    private readonly Mock<IExportarPagosFichaClientePdfCasoDeUso> _mockExportarPagosPdf;
    private readonly FichaClienteControlador _controlador;

    public FichaClienteControladorPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _mockConsultarActividadReciente = new Mock<IConsultarActividadRecienteCasoDeUso>();
        _mockConsultarDatosClientePorSponsor = new Mock<IConsultarDatosClientePorSponsorCasoDeUso>();
        _mockConsultarProductosCliente = new Mock<IConsultarProductosClienteCasoDeUso>();
        _mockConsultarInfoCliente = new Mock<IConsultarInfoClienteCasoDeUso>();
        _mockConsultarClientesListado = new Mock<IConsultarClientesListadoCasoDeUso>();
        _mockConsultarPagosInstalmentos = new Mock<IConsultarPagosInstalmentosCasoDeUso>();
        _mockConsultarSponsorsPorCliente = new Mock<IConsultarSponsorsPorClienteCasoDeUso>();
        _mockObtenerFichaVentaCliente = new Mock<IObtenerFichaVentaClienteCasoDeUso>();
        _mockCasosDeUso = new Mock<IDependenciasFichaClienteCasosDeUso>();
        _mockCasosDeUso.Setup(x => x.ConsultarActividadReciente).Returns(_mockConsultarActividadReciente.Object);
        _mockCasosDeUso.Setup(x => x.ConsultarDatosClientePorSponsor).Returns(_mockConsultarDatosClientePorSponsor.Object);
        _mockCasosDeUso.Setup(x => x.ConsultarProductosCliente).Returns(_mockConsultarProductosCliente.Object);
        _mockCasosDeUso.Setup(x => x.ConsultarInfoCliente).Returns(_mockConsultarInfoCliente.Object);
        _mockCasosDeUso.Setup(x => x.ConsultarClientesListado).Returns(_mockConsultarClientesListado.Object);
        _mockCasosDeUso.Setup(x => x.ConsultarPagosInstalmentos).Returns(_mockConsultarPagosInstalmentos.Object);
        _mockCasosDeUso.Setup(x => x.ConsultarSponsorsPorCliente).Returns(_mockConsultarSponsorsPorCliente.Object);
        _mockCasosDeUso.Setup(x => x.ObtenerFichaVentaCliente).Returns(_mockObtenerFichaVentaCliente.Object);
        _mockConsultarContrapartesFicha = new Mock<IConsultarContrapartesFichaCasoDeUso>();
        _mockCasosDeUso.Setup(x => x.ConsultarContrapartesFicha).Returns(_mockConsultarContrapartesFicha.Object);
        _mockServiciosCustomerSupport = new Mock<IDependenciasServiciosCustomerSupportFichaCliente>();
        _mockIncidentes = new Mock<IServicioIncidentesCustomerSupport>();
        _mockControlCalidad = new Mock<IServicioControlCalidadCustomerSupport>();
        _mockCitas = new Mock<IServicioCitasCustomerSupport>();
        _mockServiciosCustomerSupport.Setup(x => x.Incidentes).Returns(_mockIncidentes.Object);
        _mockServiciosCustomerSupport.Setup(x => x.ControlCalidad).Returns(_mockControlCalidad.Object);
        _mockServiciosCustomerSupport.Setup(x => x.Citas).Returns(_mockCitas.Object);

        _mockObtenerIdContratoAffinity = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        _mockServicioDependientes = new Mock<IServicioDependientes>();
        _mockExportarPagosPdf = new Mock<IExportarPagosFichaClientePdfCasoDeUso>();

        _controlador = new FichaClienteControlador(
            _mockLogger.Object,
            _mockCasosDeUso.Object,
            _mockServiciosCustomerSupport.Object,
            _mockObtenerIdContratoAffinity.Object,
            _mockServicioDependientes.Object,
            _mockExportarPagosPdf.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockObtenerIdContrato = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        var mockServicioDep = new Mock<IServicioDependientes>();
        var mockExportarPdf = new Mock<IExportarPagosFichaClientePdfCasoDeUso>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FichaClienteControlador(
                null!,
                _mockCasosDeUso.Object,
                _mockServiciosCustomerSupport.Object,
                mockObtenerIdContrato.Object,
                mockServicioDep.Object,
                mockExportarPdf.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCasosDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var mockObtenerIdContrato = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        var mockServicioDep = new Mock<IServicioDependientes>();
        var mockExportarPdf = new Mock<IExportarPagosFichaClientePdfCasoDeUso>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FichaClienteControlador(
                _mockLogger.Object,
                null!,
                _mockServiciosCustomerSupport.Object,
                mockObtenerIdContrato.Object,
                mockServicioDep.Object,
                mockExportarPdf.Object));

        Assert.Equal("casosDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServiciosCustomerSupportNull_DeberiaLanzarArgumentNullException()
    {
        var mockObtenerIdContrato = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        var mockServicioDep = new Mock<IServicioDependientes>();
        var mockExportarPdf = new Mock<IExportarPagosFichaClientePdfCasoDeUso>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FichaClienteControlador(
                _mockLogger.Object,
                _mockCasosDeUso.Object,
                null!,
                mockObtenerIdContrato.Object,
                mockServicioDep.Object,
                mockExportarPdf.Object));

        Assert.Equal("serviciosCustomerSupport", ex.ParamName);
    }

    #endregion

    #region ObtenerActividadReciente

    [Fact]
    public async Task ObtenerActividadReciente_ConIdClienteVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerActividadReciente(
            Guid.Empty,
            limite: 10,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarActividadReciente.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarActividadRecienteRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task ObtenerActividadReciente_ConLimiteInvalido_DeberiaRetornarBadRequest(int limite)
    {
        var idCliente = Guid.NewGuid();

        var resultado = await _controlador.ObtenerActividadReciente(
            idCliente,
            limite,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarActividadReciente.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarActividadRecienteRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerActividadReciente_Exitoso_DeberiaRetornarOk()
    {
        var idCliente = Guid.NewGuid();
        var respuesta = new ConsultarActividadRecienteResponse();
        _mockConsultarActividadReciente
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarActividadRecienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerActividadReciente(
            idCliente,
            limite: 10,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarActividadReciente.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarActividadRecienteRequest>(r => r.IdCliente == idCliente && r.Limite == 10),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerActividadReciente_ConExcepcion_DeberiaRetornarError500()
    {
        var idCliente = Guid.NewGuid();
        _mockConsultarActividadReciente
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarActividadRecienteRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerActividadReciente(
            idCliente,
            limite: 10,
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ObtenerProductosCliente

    [Fact]
    public async Task ObtenerProductosCliente_SinNumeroIdentificacionNiIdCliente_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerProductosCliente(
            numeroIdentificacion: null,
            idCliente: null,
            esSponsor: false,
            idSponsor: null,
            cancellationToken: CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarProductosCliente.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarProductosClienteRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerProductosCliente_ConIdCliente_DeberiaRetornarOk()
    {
        var idCliente = Guid.NewGuid();
        var respuesta = new ConsultarProductosClienteResponse();
        _mockConsultarProductosCliente
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarProductosClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerProductosCliente(
            numeroIdentificacion: null,
            idCliente,
            esSponsor: false,
            idSponsor: null,
            cancellationToken: CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarProductosCliente.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarProductosClienteRequest>(r => r.IdCliente == idCliente),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que el endpoint siempre envía SoloActivos = false para obtener productos activos e inactivos.
    /// </summary>
    [Fact]
    public async Task ObtenerProductosCliente_DeberiaInvocarCasoDeUsoConSoloActivosFalse()
    {
        var idCliente = Guid.NewGuid();
        _mockConsultarProductosCliente
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarProductosClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarProductosClienteResponse());

        await _controlador.ObtenerProductosCliente(
            numeroIdentificacion: null,
            idCliente,
            esSponsor: false,
            idSponsor: null,
            cancellationToken: CancellationToken.None);

        _mockConsultarProductosCliente.Verify(
            x => x.EjecutarAsync(
                It.Is<ConsultarProductosClienteRequest>(r => r.IdCliente == idCliente && r.SoloActivos == false),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region ObtenerInfoCliente

    [Fact]
    public async Task ObtenerInfoCliente_SinNumeroIdentificacion_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerInfoCliente(
            numeroIdentificacion: null,
            idClientes: null,
            incluirOpcionesSelects: true,
            idSponsor: null,
            idVenta: null,
            cancellationToken: CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarInfoCliente.Verify(
            x => x.EjecutarPorCedulaAsync(It.IsAny<string>(), It.IsAny<ConsultarInfoClienteRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerInfoCliente_ConNumeroIdentificacionYIdSponsor_DeberiaRetornarOkConLista()
    {
        const string cedula = "1802956159";
        var idCliente = Guid.NewGuid();
        var idSponsor = Guid.NewGuid();
        var items = new List<ConsultarInfoClientePorCedulaItem>
        {
            new ConsultarInfoClientePorCedulaItem(idCliente, new ConsultarInfoClienteResponse())
        };
        _mockConsultarInfoCliente
            .Setup(x => x.EjecutarPorCedulaAsync(It.IsAny<string>(), It.IsAny<ConsultarInfoClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(items);
        _mockConsultarProductosCliente
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarProductosClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarProductosClienteResponse());
        _mockConsultarDatosClientePorSponsor
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClientePorSponsorRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarDatosClientePorSponsorResponse());
        var tuplaFichaVacia = (Producto: (InformacionProductoDto?)null, Contratante: (IInformacionContratanteDto?)null, Titular: (IInformacionTitularDto?)null, Facturacion: (DatosFacturacionDto?)null);
        _mockObtenerFichaVentaCliente
            .Setup(x => x.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(tuplaFichaVacia));

        var resultado = await _controlador.ObtenerInfoCliente(
            cedula,
            idClientes: null,
            incluirOpcionesSelects: true,
            idSponsor: idSponsor,
            idVenta: null,
            cancellationToken: CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarInfoCliente.Verify(
            x => x.EjecutarPorCedulaAsync(cedula, It.Is<ConsultarInfoClienteRequest>(r => r.NumeroIdentificacion == cedula), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region ObtenerDatosClientePorSponsor

    [Fact]
    public async Task ObtenerDatosClientePorSponsor_ConIdSponsor_DeberiaRetornarOk()
    {
        var idSponsor = Guid.NewGuid();
        var respuesta = new ConsultarDatosClientePorSponsorResponse();
        _mockConsultarDatosClientePorSponsor
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClientePorSponsorRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerDatosClientePorSponsor(
            numeroIdentificacion: null,
            idSponsor,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarDatosClientePorSponsor.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarDatosClientePorSponsorRequest>(r => r.IdSponsor == idSponsor),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosClientePorSponsor_ConNumeroIdentificacion_DeberiaRetornarOk()
    {
        var numeroIdentificacion = "1234567890";
        var respuesta = new ConsultarDatosClientePorSponsorResponse();
        _mockConsultarDatosClientePorSponsor
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClientePorSponsorRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerDatosClientePorSponsor(
            numeroIdentificacion,
            idSponsor: null,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarDatosClientePorSponsor.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarDatosClientePorSponsorRequest>(r => r.NumeroIdentificacion == numeroIdentificacion),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosClientePorSponsor_ConIdSponsorSinNumeroIdentificacion_DeberiaRetornarOk()
    {
        var idSponsor = Guid.NewGuid();
        var respuesta = new ConsultarDatosClientePorSponsorResponse();
        _mockConsultarDatosClientePorSponsor
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClientePorSponsorRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerDatosClientePorSponsor(
            numeroIdentificacion: null,
            idSponsor,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarDatosClientePorSponsor.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarDatosClientePorSponsorRequest>(r => r.IdSponsor == idSponsor), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosClientePorSponsor_ConExcepcion_DeberiaRetornarError500()
    {
        _mockConsultarDatosClientePorSponsor
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClientePorSponsorRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerDatosClientePorSponsor(
            "1234567890",
            Guid.NewGuid(),
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ObtenerProductosCliente

    [Fact]
    public async Task ObtenerProductosCliente_SinParametros_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerProductosCliente(
            numeroIdentificacion: null,
            idCliente: null,
            esSponsor: false,
            idSponsor: null,
            cancellationToken: CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarProductosCliente.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarProductosClienteRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerProductosCliente_ConNumeroIdentificacion_DeberiaRetornarOk()
    {
        var respuesta = new ConsultarProductosClienteResponse();
        _mockConsultarProductosCliente
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarProductosClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerProductosCliente(
            "1234567890",
            idCliente: null,
            esSponsor: false,
            idSponsor: null,
            cancellationToken: CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarProductosCliente.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarProductosClienteRequest>(r => r.NumeroIdentificacion == "1234567890"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerProductosCliente_ConExcepcion_DeberiaRetornarError500()
    {
        _mockConsultarProductosCliente
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarProductosClienteRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerProductosCliente(
            "1234567890",
            idCliente: null,
            esSponsor: false,
            idSponsor: null,
            cancellationToken: CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ObtenerPagosInstalmentos

    [Fact]
    public async Task ObtenerPagosInstalmentos_SinIdContrato_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerPagosInstalmentos(
            idContratoAffinity: null,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarPagosInstalmentos.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConIdCero_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerPagosInstalmentos(
            idContratoAffinity: 0,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarPagosInstalmentos.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConIdValido_DeberiaRetornarOk()
    {
        var idContrato = 12345L;
        var respuesta = new ConsultarPagosInstalmentosResponse(null);
        _mockConsultarPagosInstalmentos
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerPagosInstalmentos(
            idContratoAffinity: idContrato,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarPagosInstalmentos.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarPagosInstalmentosRequest>(r => r.IdContratoAffinity == idContrato),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConExcepcion_DeberiaRetornarError500()
    {
        _mockConsultarPagosInstalmentos
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerPagosInstalmentos(
            idContratoAffinity: 1,
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ObtenerPagosInstalmentosPorIdVenta

    /// <summary>
    /// Verifica que el endpoint ficha/pagos/{idVenta} no expone Identification en los dependientes (privacidad).
    /// </summary>
    [Fact]
    public async Task ObtenerPagosInstalmentosPorIdVenta_Exitoso_NoDeberiaExponerIdentificationEnDependientes()
    {
        var idVenta = Guid.NewGuid();
        const long idContratoAffinity = 1000L;

        _mockObtenerIdContratoAffinity
            .Setup(x => x.EjecutarAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerIdContratoAffinityPorIdVentaResponse(idContratoAffinity));

        _mockConsultarPagosInstalmentos
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarPagosInstalmentosResponse(null));

        var dependientesExternos = new List<DependienteExternoDto>
        {
            new()
            {
                Dependent_id = 1,
                Identification = "1234567890",
                Identification_type = "C",
                Names = "Nombre",
                Surnames = "Apellido",
                Birthdate = "1990-01-15",
                Relationship = "Hijo",
                Gender = "M",
                Age = 30
            }
        };
        _mockServicioDependientes
            .Setup(x => x.ObtenerDependientesAsync(idContratoAffinity.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(dependientesExternos);

        var resultado = await _controlador.ObtenerPagosInstalmentosPorIdVenta(idVenta, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var respuestaApi = Assert.IsType<RespuestaApi<FichaPagosPorVentaResponse>>(ok.Value);
        Assert.NotNull(respuestaApi.Data);
        Assert.NotNull(respuestaApi.Data.Dependientes);
        var dependiente = Assert.Single(respuestaApi.Data.Dependientes);
        Assert.Equal(string.Empty, dependiente.Identification);
    }

    #endregion

    #region ObtenerInfoCliente - casos adicionales

    [Fact]
    public async Task ObtenerInfoCliente_ConExcepcion_DeberiaRetornarError500()
    {
        _mockConsultarInfoCliente
            .Setup(x => x.EjecutarPorCedulaAsync(It.IsAny<string>(), It.IsAny<ConsultarInfoClienteRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerInfoCliente(
            "1234567890",
            idClientes: null,
            incluirOpcionesSelects: true,
            idSponsor: Guid.NewGuid(),
            idVenta: null,
            cancellationToken: CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ObtenerIncidentes

    [Fact]
    public async Task ObtenerIncidentes_ConIdClienteVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerIncidentes(
            idCliente: string.Empty,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockIncidentes.Verify(
            x => x.ObtenerIncidentesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerIncidentes_ConIdClienteValido_DeberiaRetornarOk()
    {
        var idCliente = "client-001";
        var lista = new List<IncidenteExternoDto>();
        _mockIncidentes
            .Setup(x => x.ObtenerIncidentesAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lista);

        var resultado = await _controlador.ObtenerIncidentes(
            idCliente,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockIncidentes.Verify(
            x => x.ObtenerIncidentesAsync(idCliente, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerIncidentes_ConExcepcion_DeberiaRetornarError500()
    {
        _mockIncidentes
            .Setup(x => x.ObtenerIncidentesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerIncidentes(
            "client-001",
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ObtenerControlCalidad

    [Fact]
    public async Task ObtenerControlCalidad_ConIdClienteVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerControlCalidad(
            idCliente: string.Empty,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockControlCalidad.Verify(
            x => x.ObtenerControlCalidadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerControlCalidad_ConIdClienteValido_DeberiaRetornarOk()
    {
        var idCliente = "client-001";
        var lista = new List<ControlCalidadExternoDto>();
        _mockControlCalidad
            .Setup(x => x.ObtenerControlCalidadAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lista);

        var resultado = await _controlador.ObtenerControlCalidad(
            idCliente,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockControlCalidad.Verify(
            x => x.ObtenerControlCalidadAsync(idCliente, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerControlCalidad_ConExcepcion_DeberiaRetornarError500()
    {
        _mockControlCalidad
            .Setup(x => x.ObtenerControlCalidadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerControlCalidad(
            "client-001",
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ObtenerCitas

    [Fact]
    public async Task ObtenerCitas_ConIdClienteVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerCitas(
            idCliente: string.Empty,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockCitas.Verify(
            x => x.ObtenerCitasAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerCitas_ConIdClienteValido_DeberiaRetornarOk()
    {
        var idCliente = "client-001";
        var lista = new List<CitaExternoDto>();
        _mockCitas
            .Setup(x => x.ObtenerCitasAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lista);

        var resultado = await _controlador.ObtenerCitas(
            idCliente,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockCitas.Verify(
            x => x.ObtenerCitasAsync(idCliente, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerCitas_ConExcepcion_DeberiaRetornarError500()
    {
        _mockCitas
            .Setup(x => x.ObtenerCitasAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerCitas(
            "client-001",
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ObtenerClientes

    [Fact]
    public async Task ObtenerClientes_ConRequestValido_DeberiaInvocarCasoDeUsoYRetornarOk()
    {
        var request = new ConsultarClientesListadoRequest
        {
            Pagina = 2,
            TamanoPagina = 25,
            IdSponsor = Guid.NewGuid(),
            Busqueda = "test"
        };
        var respuesta = new ConsultarClientesListadoResponse
        {
            Clientes = new List<ClienteListadoDto>(),
            TotalRegistros = 0,
            Pagina = 2,
            TamanoPagina = 25
        };
        _mockConsultarClientesListado
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarClientesListadoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerClientes(
            request,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarClientesListado.Verify(
            x => x.EjecutarAsync(
                It.Is<ConsultarClientesListadoRequest>(r =>
                    r.Pagina == 2 && r.TamanoPagina == 25 && r.IdSponsor == request.IdSponsor && r.Busqueda == "test"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerClientes_ConRequestNulo_DeberiaUsarValoresPorDefectoYRetornarOk()
    {
        var respuesta = new ConsultarClientesListadoResponse
        {
            Clientes = new List<ClienteListadoDto>(),
            TotalRegistros = 0,
            Pagina = 1,
            TamanoPagina = 50
        };
        _mockConsultarClientesListado
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarClientesListadoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerClientes(
            request: null,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarClientesListado.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarClientesListadoRequest>(r => r.Pagina == 1 && r.TamanoPagina == 50),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerClientes_ConExcepcion_DeberiaRetornarError500()
    {
        _mockConsultarClientesListado
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarClientesListadoRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerClientes(
            new ConsultarClientesListadoRequest(),
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion

    #region ObtenerContrapartesFicha

    [Fact]
    public async Task ObtenerContrapartesFicha_ConIdClienteVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerContrapartesFicha(
            Guid.Empty,
            "titular",
            idVenta: null,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarContrapartesFicha.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarContrapartesFichaRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerContrapartesFicha_ConRolVacio_DeberiaRetornarBadRequest()
    {
        var idCliente = Guid.NewGuid();

        var resultado = await _controlador.ObtenerContrapartesFicha(
            idCliente,
            "",
            idVenta: null,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarContrapartesFicha.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarContrapartesFichaRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerContrapartesFicha_ConRolInvalido_DeberiaRetornarBadRequest()
    {
        var idCliente = Guid.NewGuid();

        var resultado = await _controlador.ObtenerContrapartesFicha(
            idCliente,
            "otro",
            idVenta: null,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarContrapartesFicha.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarContrapartesFichaRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerContrapartesFicha_ConParametrosValidosRolTitular_DeberiaRetornarOk()
    {
        var idCliente = Guid.NewGuid();
        var respuesta = new ConsultarContrapartesFichaResponse
        {
            Contratante = new ContraparteContratanteItem(Guid.NewGuid(), new InformacionIntervinienteBaseDto { NombresApellidos = "Contratante" }),
            Titulares = new List<ContraparteTitularItem>()
        };
        _mockConsultarContrapartesFicha
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarContrapartesFichaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerContrapartesFicha(
            idCliente,
            "titular",
            idVenta: null,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarContrapartesFicha.Verify(
            x => x.EjecutarAsync(
                It.Is<ConsultarContrapartesFichaRequest>(r => r.IdCliente == idCliente && r.Rol == "titular" && r.IdVenta == null),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerContrapartesFicha_ConParametrosValidosRolContratante_DeberiaRetornarOk()
    {
        var idCliente = Guid.NewGuid();
        var respuesta = new ConsultarContrapartesFichaResponse
        {
            Contratante = null,
            Titulares = new List<ContraparteTitularItem>
            {
                new(Guid.NewGuid(), new InformacionIntervinienteBaseDto { NombresApellidos = "Titular 1" })
            }
        };
        _mockConsultarContrapartesFicha
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarContrapartesFichaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerContrapartesFicha(
            idCliente,
            "contratante",
            idVenta: null,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarContrapartesFicha.Verify(
            x => x.EjecutarAsync(
                It.Is<ConsultarContrapartesFichaRequest>(r => r.IdCliente == idCliente && r.Rol == "contratante"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerContrapartesFicha_ConRolTitularYContratante_DeberiaNormalizarYRetornarOk()
    {
        var idCliente = Guid.NewGuid();
        var respuesta = new ConsultarContrapartesFichaResponse
        {
            Contratante = new ContraparteContratanteItem(Guid.NewGuid(), new InformacionIntervinienteBaseDto { NombresApellidos = "C" }),
            Titulares = new List<ContraparteTitularItem>()
        };
        _mockConsultarContrapartesFicha
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarContrapartesFichaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerContrapartesFicha(
            idCliente,
            "contratante, titular",
            idVenta: null,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarContrapartesFicha.Verify(
            x => x.EjecutarAsync(
                It.Is<ConsultarContrapartesFichaRequest>(r => r.IdCliente == idCliente && r.Rol == "titular,contratante"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerContrapartesFicha_ConExcepcion_DeberiaRetornarError500()
    {
        _mockConsultarContrapartesFicha
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarContrapartesFichaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerContrapartesFicha(
            Guid.NewGuid(),
            "titular",
            idVenta: null,
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    #endregion
}
