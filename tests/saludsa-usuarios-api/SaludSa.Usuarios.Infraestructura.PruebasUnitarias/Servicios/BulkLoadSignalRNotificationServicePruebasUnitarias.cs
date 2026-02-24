using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadSignalRNotificationService"/>.
/// </summary>
public class BulkLoadSignalRNotificationServicePruebasUnitarias
{
    private static (Mock<IHubContext<BulkLoadJobHub>>, Mock<IClientProxy>) CrearMocksHub()
    {
        var mockClientProxy = new Mock<IClientProxy>();
        mockClientProxy
            .Setup(c => c.SendCoreAsync(It.IsAny<string>(), It.IsAny<object[]>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var mockClients = new Mock<IHubClients>();
        mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockClientProxy.Object);

        var mockHubContext = new Mock<IHubContext<BulkLoadJobHub>>();
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        return (mockHubContext, mockClientProxy);
    }

    [Fact]
    public void Constructor_ConHubContextNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILogger<BulkLoadSignalRNotificationService>>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadSignalRNotificationService(null!, mockLogger.Object));
        Assert.Equal("hubContext", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var (mockHubContext, _) = CrearMocksHub();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadSignalRNotificationService(mockHubContext.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task NotificarProgresoAsync_Exito_NoDeberiaLanzar()
    {
        var (mockHubContext, _) = CrearMocksHub();
        var mockLogger = new Mock<ILogger<BulkLoadSignalRNotificationService>>();
        mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        var servicio = new BulkLoadSignalRNotificationService(mockHubContext.Object, mockLogger.Object);
        var progreso = new BulkLoadProgresoDto("Procesando", 50, 100, 45, 5, "Procesando filas");

        await servicio.NotificarProgresoAsync("job-1", progreso, CancellationToken.None);
    }

    [Fact]
    public async Task NotificarProgresoAsync_Excepcion_DeberiaLanzarInvalidOperationException()
    {
        var mockClientProxy = new Mock<IClientProxy>();
        mockClientProxy
            .Setup(c => c.SendCoreAsync(It.IsAny<string>(), It.IsAny<object[]>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SignalR error"));

        var mockClients = new Mock<IHubClients>();
        mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockClientProxy.Object);

        var mockHubContext = new Mock<IHubContext<BulkLoadJobHub>>();
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        var mockLogger = new Mock<ILogger<BulkLoadSignalRNotificationService>>();
        var servicio = new BulkLoadSignalRNotificationService(mockHubContext.Object, mockLogger.Object);
        var progreso = new BulkLoadProgresoDto("Procesando", 50, 100, 45, 5, null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.NotificarProgresoAsync("job-1", progreso, CancellationToken.None));

        Assert.Contains("notificación de progreso", ex.Message);
        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public async Task NotificarCompletadoAsync_Exito_NoDeberiaLanzar()
    {
        var (mockHubContext, _) = CrearMocksHub();
        var mockLogger = new Mock<ILogger<BulkLoadSignalRNotificationService>>();
        mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        var servicio = new BulkLoadSignalRNotificationService(mockHubContext.Object, mockLogger.Object);

        await servicio.NotificarCompletadoAsync("job-1", 100, 95, 5, CancellationToken.None);
    }

    [Fact]
    public async Task NotificarCompletadoAsync_Excepcion_DeberiaLanzarInvalidOperationException()
    {
        var mockClientProxy = new Mock<IClientProxy>();
        mockClientProxy
            .Setup(c => c.SendCoreAsync(It.IsAny<string>(), It.IsAny<object[]>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SignalR error"));

        var mockClients = new Mock<IHubClients>();
        mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockClientProxy.Object);

        var mockHubContext = new Mock<IHubContext<BulkLoadJobHub>>();
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        var mockLogger = new Mock<ILogger<BulkLoadSignalRNotificationService>>();
        var servicio = new BulkLoadSignalRNotificationService(mockHubContext.Object, mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.NotificarCompletadoAsync("job-1", 100, 95, 5, CancellationToken.None));

        Assert.Contains("notificación de completado", ex.Message);
    }

    [Fact]
    public async Task NotificarFallidoAsync_Exito_NoDeberiaLanzar()
    {
        var (mockHubContext, _) = CrearMocksHub();
        var mockLogger = new Mock<ILogger<BulkLoadSignalRNotificationService>>();

        var servicio = new BulkLoadSignalRNotificationService(mockHubContext.Object, mockLogger.Object);

        await servicio.NotificarFallidoAsync("job-1", "Error de validación", null, CancellationToken.None);
    }

    [Fact]
    public async Task NotificarFallidoAsync_Excepcion_DeberiaLanzarInvalidOperationException()
    {
        var mockClientProxy = new Mock<IClientProxy>();
        mockClientProxy
            .Setup(c => c.SendCoreAsync(It.IsAny<string>(), It.IsAny<object[]>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SignalR error"));

        var mockClients = new Mock<IHubClients>();
        mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockClientProxy.Object);

        var mockHubContext = new Mock<IHubContext<BulkLoadJobHub>>();
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        var mockLogger = new Mock<ILogger<BulkLoadSignalRNotificationService>>();
        var servicio = new BulkLoadSignalRNotificationService(mockHubContext.Object, mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.NotificarFallidoAsync("job-1", "Error", null, CancellationToken.None));

        Assert.Contains("notificación de fallo", ex.Message);
    }
}
