using Moq;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ClientePerfilGrpc"/>.
/// </summary>
public class ClientePerfilGrpcPruebasUnitarias
{
    [Fact]
    public void Constructor_ConClientNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ClientePerfilGrpc(null!, mockLogger.Object));

        Assert.Equal("client", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockClient = new Mock<PerfilGrpc.PerfilGrpcClient>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ClientePerfilGrpc(mockClient.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_NoDeberiaLanzar()
    {
        var mockClient = new Mock<PerfilGrpc.PerfilGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        var cliente = new ClientePerfilGrpc(mockClient.Object, mockLogger.Object);

        Assert.NotNull(cliente);
    }
}
