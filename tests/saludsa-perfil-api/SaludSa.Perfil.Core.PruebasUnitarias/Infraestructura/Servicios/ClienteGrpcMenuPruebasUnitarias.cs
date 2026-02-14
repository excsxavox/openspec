using Moq;
using Microsoft.Extensions.Logging;
using SaludSa.Perfil.Core.Constantes;
using SaludSa.Perfil.Infraestructura.Servicios;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Infraestructura.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ClienteGrpcMenu"/>
/// </summary>
public class ClienteGrpcMenuPruebasUnitarias
{
    private readonly Mock<MenuGrpc.MenuGrpcClient> _mockClienteGrpc;
    private readonly Mock<ILogger<ClienteGrpcMenu>> _mockLogger;
    private readonly ClienteGrpcMenu _clienteGrpcMenu;

    public ClienteGrpcMenuPruebasUnitarias()
    {
        _mockClienteGrpc = new Mock<MenuGrpc.MenuGrpcClient>();
        _mockLogger = new Mock<ILogger<ClienteGrpcMenu>>();
        _clienteGrpcMenu = new ClienteGrpcMenu(
            _mockClienteGrpc.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task ObtenerComponentePorCodigoAsync_ConCodigoValido_DeberiaLanzarNotImplementedException()
    {
        // Arrange
        var codigoComponente = CodigosComponenteUI.VENTAS;

        // Act & Assert
        var excepcion = await Assert.ThrowsAsync<NotImplementedException>(
            () => _clienteGrpcMenu.ObtenerComponentePorCodigoAsync(codigoComponente));

        Assert.NotNull(excepcion);
        Assert.Contains("ObtenerComponentePorCodigoAsync", excepcion.Message);
        Assert.Contains("servicio de menú", excepcion.Message);
        Assert.Contains(codigoComponente, excepcion.Message);
    }

    [Fact]
    public async Task ObtenerComponentePorCodigoAsync_ConCodigoVacio_DeberiaLanzarNotImplementedException()
    {
        // Arrange
        var codigoComponente = string.Empty;

        // Act & Assert
        var excepcion = await Assert.ThrowsAsync<NotImplementedException>(
            () => _clienteGrpcMenu.ObtenerComponentePorCodigoAsync(codigoComponente));

        Assert.NotNull(excepcion);
        Assert.Contains("ObtenerComponentePorCodigoAsync", excepcion.Message);
        Assert.Contains(codigoComponente, excepcion.Message);
    }

    [Fact]
    public async Task ObtenerComponentePorCodigoAsync_ConCodigoNull_DeberiaLanzarNotImplementedException()
    {
        // Arrange
        string? codigoComponente = null;

        // Act & Assert
        var excepcion = await Assert.ThrowsAsync<NotImplementedException>(
            () => _clienteGrpcMenu.ObtenerComponentePorCodigoAsync(codigoComponente!));

        Assert.NotNull(excepcion);
        Assert.Contains("ObtenerComponentePorCodigoAsync", excepcion.Message);
    }
}
