using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadServiceBusService"/>.
/// Solo se prueban escenarios que no requieren conexión real a Azure Service Bus (constructor y validación de configuración).
/// Los métodos que envían mensajes (EnviarJobParaProcesarAsync, PublicarEventoProgresoAsync, etc.) requieren
/// integración con Service Bus o una abstracción del cliente para pruebas unitarias completas.
/// </summary>
public class BulkLoadServiceBusServicePruebasUnitarias
{
    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockConfiguracion = new Mock<IConfiguration>();
        mockConfiguracion
            .Setup(c => c["ServiceBus:ConnectionString"])
            .Returns("Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=test;SharedAccessKey=abc");

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadServiceBusService(mockConfiguracion.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConnectionStringNull_DeberiaLanzarInvalidOperationException()
    {
        var mockConfiguracion = new Mock<IConfiguration>();
        mockConfiguracion
            .Setup(c => c["ServiceBus:ConnectionString"])
            .Returns((string?)null);

        var mockLoggerEventGrid = new Mock<ILoggerPort>();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            new BulkLoadServiceBusService(mockConfiguracion.Object, mockLoggerEventGrid.Object));

        Assert.Contains("ServiceBus:ConnectionString", ex.Message);
    }

    #endregion
}
