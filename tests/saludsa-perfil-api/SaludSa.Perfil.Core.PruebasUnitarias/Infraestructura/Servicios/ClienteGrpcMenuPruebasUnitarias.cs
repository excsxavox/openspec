using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Perfil.Infraestructura.Servicios;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Infraestructura.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ClienteGrpcMenu"/>
/// </summary>
public class ClienteGrpcMenuPruebasUnitarias
{
    [Fact]
    public void Constructor_ConClienteNull_DeberiaLanzarArgumentNullException()
    {
        // Arrange
        var mockLogger = new Mock<ILoggerPort>();

        // Act & Assert
        var excepcion = Assert.Throws<ArgumentNullException>(() =>
            new ClienteGrpcMenu(null!, mockLogger.Object));

        Assert.Equal("cliente", excepcion.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        // Arrange
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();

        // Act & Assert
        var excepcion = Assert.Throws<ArgumentNullException>(() =>
            new ClienteGrpcMenu(mockCliente.Object, null!));

        Assert.Equal("loggerEventGrid", excepcion.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        // Arrange
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        // Act
        var cliente = new ClienteGrpcMenu(mockCliente.Object, mockLogger.Object);

        // Assert
        Assert.NotNull(cliente);
    }
}
