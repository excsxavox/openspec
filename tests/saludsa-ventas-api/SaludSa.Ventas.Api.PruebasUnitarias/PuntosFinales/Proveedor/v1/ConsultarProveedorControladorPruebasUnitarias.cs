using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Proveedor.v1;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using Xunit;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Proveedor.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarProveedorControlador"/>.
/// </summary>
public class ConsultarProveedorControladorPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IServicioServiciosAsistenciaPorClienteCompania> _mockServicioServiciosAsistencia;
    private readonly Mock<IServicioCrearSolicitudAsistenciaCustomerSupport> _mockServicioCrearSolicitudAsistencia;
    private readonly ConsultarProveedorControlador _controlador;

    public ConsultarProveedorControladorPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _mockServicioServiciosAsistencia = new Mock<IServicioServiciosAsistenciaPorClienteCompania>();
        _mockServicioCrearSolicitudAsistencia = new Mock<IServicioCrearSolicitudAsistenciaCustomerSupport>();
        _controlador = new ConsultarProveedorControlador(
            _mockServicioServiciosAsistencia.Object,
            _mockServicioCrearSolicitudAsistencia.Object,
            _mockLogger.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    #region Constructor

    [Fact]
    public void Constructor_ConServicioServiciosAsistenciaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProveedorControlador(
                null!,
                _mockServicioCrearSolicitudAsistencia.Object,
                _mockLogger.Object));
        Assert.Equal("servicioServiciosAsistencia", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCrearSolicitudAsistenciaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProveedorControlador(
                _mockServicioServiciosAsistencia.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("servicioCrearSolicitudAsistencia", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProveedorControlador(
                _mockServicioServiciosAsistencia.Object,
                _mockServicioCrearSolicitudAsistencia.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerServiciosAsistencia

    [Fact]
    public async Task ObtenerServiciosAsistencia_ConClientIdentificationVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerServiciosAsistencia(
            string.Empty,
            "123",
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockServicioServiciosAsistencia.Verify(
            x => x.ObtenerServiciosAsistenciaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerServiciosAsistencia_ConAssistanceCompanyIdVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerServiciosAsistencia(
            "0912345678",
            string.Empty,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockServicioServiciosAsistencia.Verify(
            x => x.ObtenerServiciosAsistenciaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerServiciosAsistencia_ConParametrosValidosYServicioRetornaNull_DeberiaRetornar502()
    {
        _mockServicioServiciosAsistencia
            .Setup(x => x.ObtenerServiciosAsistenciaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ServiciosAsistenciaClienteResponse?)null);

        var resultado = await _controlador.ObtenerServiciosAsistencia(
            "0912345678",
            "456",
            CancellationToken.None);

        var statusCodeResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status502BadGateway, statusCodeResult.StatusCode);
    }

    [Fact]
    public async Task ObtenerServiciosAsistencia_Exitoso_DeberiaRetornarOk()
    {
        var respuesta = new ServiciosAsistenciaClienteResponse
        {
            Status = true,
            Data = new ServiciosAsistenciaData(),
            Message = "Ok"
        };
        _mockServicioServiciosAsistencia
            .Setup(x => x.ObtenerServiciosAsistenciaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerServiciosAsistencia(
            "0912345678",
            "456",
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockServicioServiciosAsistencia.Verify(
            x => x.ObtenerServiciosAsistenciaAsync("0912345678", "456", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerServiciosAsistencia_ConExcepcion_DeberiaRetornarError500()
    {
        _mockServicioServiciosAsistencia
            .Setup(x => x.ObtenerServiciosAsistenciaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerServiciosAsistencia(
            "0912345678",
            "456",
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        _mockLogger.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("servicios de asistencia")), It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerServiciosAsistencia_ConParametrosNull_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerServiciosAsistencia(
            null,
            null,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    #endregion

    #region CrearSolicitudAsistencia

    [Fact]
    public async Task CrearSolicitudAsistencia_ConBodyNull_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.CrearSolicitudAsistencia(
            null,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockServicioCrearSolicitudAsistencia.Verify(
            x => x.CrearSolicitudAsistenciaAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConContractIdCero_DeberiaRetornarBadRequest()
    {
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 0,
            RequestTypeId = 1,
            UserId = 1
        };

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockServicioCrearSolicitudAsistencia.Verify(
            x => x.CrearSolicitudAsistenciaAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConRequestTypeIdCero_DeberiaRetornarBadRequest()
    {
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 1,
            RequestTypeId = 0,
            UserId = 1
        };

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConUserIdCero_DeberiaRetornarBadRequest()
    {
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 1,
            RequestTypeId = 1,
            UserId = 0
        };

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConParametrosValidosYServicioRetornaNull_DeberiaRetornar502()
    {
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 1,
            RequestTypeId = 1,
            UserId = 1
        };
        _mockServicioCrearSolicitudAsistencia
            .Setup(x => x.CrearSolicitudAsistenciaAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CrearSolicitudAsistenciaResponse?)null);

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var statusCodeResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status502BadGateway, statusCodeResult.StatusCode);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_Exitoso_DeberiaRetornarOk()
    {
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 100,
            RequestTypeId = 2,
            UserId = 50
        };
        var respuesta = new CrearSolicitudAsistenciaResponse
        {
            Status = true,
            Data = new CrearSolicitudAsistenciaData { CustomerServiceId = 999 },
            Message = "Ok"
        };
        _mockServicioCrearSolicitudAsistencia
            .Setup(x => x.CrearSolicitudAsistenciaAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockServicioCrearSolicitudAsistencia.Verify(
            x => x.CrearSolicitudAsistenciaAsync(100, 2, 50, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConExcepcion_DeberiaRetornarError500()
    {
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 1,
            RequestTypeId = 1,
            UserId = 1
        };
        _mockServicioCrearSolicitudAsistencia
            .Setup(x => x.CrearSolicitudAsistenciaAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        _mockLogger.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("solicitud de asistencia")), It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConContractIdNegativo_DeberiaRetornarBadRequest()
    {
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = -1,
            RequestTypeId = 1,
            UserId = 1
        };

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    #endregion
}
