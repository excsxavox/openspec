using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioUsuarios"/>.
/// Solo se prueban constructores con parámetros null que no requieren mock de UsuariosGrpcClient (clase gRPC).
/// </summary>
public class ServicioUsuariosPruebasUnitarias
{
    private readonly Mock<IUsuariosGrpcClient> _mockUsuariosGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioUsuariosPruebasUnitarias()
    {
        _mockUsuariosGrpcClient = new Mock<IUsuariosGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConUsuariosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioUsuarios(null!, null!, _mockLogger.Object));
        Assert.Equal("usuariosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConUsuariosGrpcClientDirectoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioUsuarios(_mockUsuariosGrpcClient.Object, null!, _mockLogger.Object));
        Assert.Equal("usuariosGrpcClientDirecto", ex.ParamName);
    }

}
