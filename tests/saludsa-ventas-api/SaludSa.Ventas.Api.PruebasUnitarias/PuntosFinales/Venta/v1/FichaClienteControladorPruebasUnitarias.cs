using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using Xunit;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Venta.v1;

/// <summary>
/// Pruebas unitarias para <see cref="FichaClienteControlador"/>.
/// </summary>
public class FichaClienteControladorPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IConsultarDatosClientePorSponsorCasoDeUso> _mockConsultarDatosClientePorSponsor;
    private readonly Mock<IConsultarProductosClienteCasoDeUso> _mockConsultarProductosCliente;
    private readonly Mock<IConsultarInfoClienteCasoDeUso> _mockConsultarInfoCliente;
    private readonly Mock<IConsultarClientesListadoCasoDeUso> _mockConsultarClientesListado;
    private readonly Mock<IDependenciasServiciosCustomerSupportFichaCliente> _mockServiciosCustomerSupport;
    private readonly FichaClienteControlador _controlador;

    public FichaClienteControladorPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _mockConsultarDatosClientePorSponsor = new Mock<IConsultarDatosClientePorSponsorCasoDeUso>();
        _mockConsultarProductosCliente = new Mock<IConsultarProductosClienteCasoDeUso>();
        _mockConsultarInfoCliente = new Mock<IConsultarInfoClienteCasoDeUso>();
        _mockConsultarClientesListado = new Mock<IConsultarClientesListadoCasoDeUso>();
        _mockServiciosCustomerSupport = new Mock<IDependenciasServiciosCustomerSupportFichaCliente>();
        var mockIncidentes = new Mock<IServicioIncidentesCustomerSupport>();
        var mockControlCalidad = new Mock<IServicioControlCalidadCustomerSupport>();
        var mockCitas = new Mock<IServicioCitasCustomerSupport>();
        _mockServiciosCustomerSupport.Setup(x => x.Incidentes).Returns(mockIncidentes.Object);
        _mockServiciosCustomerSupport.Setup(x => x.ControlCalidad).Returns(mockControlCalidad.Object);
        _mockServiciosCustomerSupport.Setup(x => x.Citas).Returns(mockCitas.Object);

        _controlador = new FichaClienteControlador(
            _mockLogger.Object,
            _mockConsultarDatosClientePorSponsor.Object,
            _mockConsultarProductosCliente.Object,
            _mockConsultarInfoCliente.Object,
            _mockConsultarClientesListado.Object,
            _mockServiciosCustomerSupport.Object)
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
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FichaClienteControlador(
                null!,
                _mockConsultarDatosClientePorSponsor.Object,
                _mockConsultarProductosCliente.Object,
                _mockConsultarInfoCliente.Object,
                _mockConsultarClientesListado.Object,
                _mockServiciosCustomerSupport.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerProductosCliente

    [Fact]
    public async Task ObtenerProductosCliente_SinNumeroIdentificacionNiIdCliente_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerProductosCliente(
            numeroIdentificacion: null,
            idCliente: null,
            CancellationToken.None);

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
            CancellationToken.None);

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
            CancellationToken.None);

        _mockConsultarProductosCliente.Verify(
            x => x.EjecutarAsync(
                It.Is<ConsultarProductosClienteRequest>(r => r.IdCliente == idCliente && r.SoloActivos == false),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region ObtenerInfoCliente

    [Fact]
    public async Task ObtenerInfoCliente_SinNumeroIdentificacionNiIdCliente_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerInfoCliente(
            numeroIdentificacion: null,
            idCliente: null,
            incluirOpcionesSelects: true,
            idSponsor: null,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarInfoCliente.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarInfoClienteRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerInfoCliente_ConIdCliente_DeberiaRetornarOk()
    {
        var idCliente = Guid.NewGuid();
        var respuesta = new ConsultarInfoClienteResponse();
        _mockConsultarInfoCliente
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarInfoClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);
        _mockConsultarProductosCliente
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarProductosClienteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarProductosClienteResponse());
        _mockConsultarDatosClientePorSponsor
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClientePorSponsorRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarDatosClientePorSponsorResponse());

        var resultado = await _controlador.ObtenerInfoCliente(
            numeroIdentificacion: null,
            idCliente,
            incluirOpcionesSelects: true,
            idSponsor: null,
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarInfoCliente.Verify(
            x => x.EjecutarAsync(It.Is<ConsultarInfoClienteRequest>(r => r.IdCliente == idCliente),
                It.IsAny<CancellationToken>()),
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

    #endregion

    #region ObtenerClientes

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
}
