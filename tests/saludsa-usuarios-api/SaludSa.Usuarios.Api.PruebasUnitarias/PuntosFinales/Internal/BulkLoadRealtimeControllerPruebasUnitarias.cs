using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Internal;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Internal;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadRealtimeController"/>.
/// </summary>
public class BulkLoadRealtimeControllerPruebasUnitarias
{
    private readonly Mock<IRealtimeNotificationService> _mockNotificationService;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly BulkLoadRealtimeController _controlador;

    public BulkLoadRealtimeControllerPruebasUnitarias()
    {
        _mockNotificationService = new Mock<IRealtimeNotificationService>();
        _mockLogger = new Mock<ILoggerPort>();
        _controlador = new BulkLoadRealtimeController(_mockNotificationService.Object, _mockLogger.Object);
        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    [Fact]
    public void Constructor_ConNotificationServiceNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadRealtimeController(null!, _mockLogger.Object));
        Assert.Equal("notificationService", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadRealtimeController(_mockNotificationService.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task Notificar_ConTipoEventoProgreso_DeberiaRetornarOk()
    {
        var notification = new BulkLoadJobNotificationDto(
            "progreso",
            "job-1",
            "Procesando",
            50,
            null,
            100,
            50,
            0,
            null);

        var resultado = await _controlador.Notificar(notification);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        _mockNotificationService.Verify(
            s => s.NotificarProgresoAsync(It.IsAny<string>(), It.IsAny<BulkLoadProgresoDto>()),
            Times.Once);
    }

    [Fact]
    public async Task Notificar_ConTipoEventoCompletado_DeberiaRetornarOk()
    {
        var notification = new BulkLoadJobNotificationDto(
            "completado",
            "job-1",
            null,
            null,
            null,
            100,
            98,
            2,
            null);

        var resultado = await _controlador.Notificar(notification);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        _mockNotificationService.Verify(
            s => s.NotificarCompletadoAsync("job-1", 100, 98, 2),
            Times.Once);
    }

    [Fact]
    public async Task Notificar_ConTipoEventoFallido_DeberiaRetornarOk()
    {
        var notification = new BulkLoadJobNotificationDto(
            "fallido",
            "job-1",
            null,
            null,
            "Error de validación",
            null,
            null,
            null,
            null);

        var resultado = await _controlador.Notificar(notification);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        _mockNotificationService.Verify(
            s => s.NotificarFallidoAsync("job-1", "Error de validación", null),
            Times.Once);
    }

    [Fact]
    public async Task Notificar_ConTipoEventoNoReconocido_DeberiaRetornarBadRequest()
    {
        var notification = new BulkLoadJobNotificationDto(
            "tipo-invalido",
            "job-1",
            null,
            null,
            null,
            null,
            null,
            null,
            null);

        var resultado = await _controlador.Notificar(notification);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockNotificationService.Verify(
            s => s.NotificarProgresoAsync(It.IsAny<string>(), It.IsAny<BulkLoadProgresoDto>()),
            Times.Never);
    }

    [Fact]
    public async Task Notificar_CuandoServicioLanzaExcepcion_DeberiaRetornarStatusCode500()
    {
        var notification = new BulkLoadJobNotificationDto(
            "progreso",
            "job-1",
            null,
            null,
            null,
            null,
            null,
            null,
            null);

        _mockNotificationService
            .Setup(s => s.NotificarProgresoAsync(It.IsAny<string>(), It.IsAny<BulkLoadProgresoDto>()))
            .ThrowsAsync(new InvalidOperationException("Error de SignalR"));

        var resultado = await _controlador.Notificar(notification);

        var statusCode = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, statusCode.StatusCode);
    }
}
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Internal;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Internal;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadRealtimeController"/>.
/// </summary>
public class BulkLoadRealtimeControllerPruebasUnitarias
{
    private readonly Mock<IRealtimeNotificationService> _mockNotificationService;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly BulkLoadRealtimeController _controlador;

    public BulkLoadRealtimeControllerPruebasUnitarias()
    {
        _mockNotificationService = new Mock<IRealtimeNotificationService>();
        _mockLogger = new Mock<ILoggerPort>();
        _controlador = new BulkLoadRealtimeController(
            _mockNotificationService.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task Notificar_CuandoTipoEventoInvalido_DeberiaRetornarBadRequest()
    {
        var notification = new BulkLoadJobNotificationDto("evento_desconocido", "job-1");

        var resultado = await _controlador.Notificar(notification);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task Notificar_CuandoServicioLanzaExcepcion_DeberiaRetornar500()
    {
        var notification = new BulkLoadJobNotificationDto("progreso", "job-1");
        _mockNotificationService
            .Setup(s => s.NotificarProgresoAsync(It.IsAny<string>(), It.IsAny<BulkLoadProgresoDto>()))
            .ThrowsAsync(new InvalidOperationException("Error de hub"));

        var resultado = await _controlador.Notificar(notification);

        var statusResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, statusResult.StatusCode);
    }
}
