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
        var notification = new BulkLoadJobNotificationDto
        {
            JobId = "job-1",
            TipoEvento = "evento_desconocido"
        };

        var resultado = await _controlador.Notificar(notification);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task Notificar_CuandoServicioLanzaExcepcion_DeberiaRetornar500()
    {
        var notification = new BulkLoadJobNotificationDto
        {
            JobId = "job-1",
            TipoEvento = "progreso"
        };
        _mockNotificationService
            .Setup(s => s.NotificarProgresoAsync(It.IsAny<string>(), It.IsAny<BulkLoadProgresoDto>()))
            .ThrowsAsync(new InvalidOperationException("Error de hub"));

        var resultado = await _controlador.Notificar(notification);

        var statusResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, statusResult.StatusCode);
    }
}
