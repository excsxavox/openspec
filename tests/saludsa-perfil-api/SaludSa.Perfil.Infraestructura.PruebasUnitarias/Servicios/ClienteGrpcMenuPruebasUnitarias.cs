using Grpc.Core;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Perfil.Infraestructura.Servicios;

namespace SaludSa.Perfil.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ClienteGrpcMenu"/>.
/// </summary>
public class ClienteGrpcMenuPruebasUnitarias
{
    [Fact]
    public async Task ObtenerComponentesPorIdsAsync_Exitoso_DeberiaMapearRespuesta()
    {
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        var respuesta = new ObtenerComponentesRespuesta();
        respuesta.Componentes.Add(new ComponenteUIGrpc
        {
            Id = Guid.NewGuid().ToString(),
            Codigo = "MENU",
            Nombre = "Menu",
            Orden = 1,
            EsVisible = true,
            Activo = true
        });

        mockCliente
            .Setup(x => x.ObtenerComponentesAsync(
                It.IsAny<ObtenerComponentesSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(CrearRespuestaGrpc(respuesta));

        var servicio = new ClienteGrpcMenu(mockCliente.Object, mockLogger.Object);
        var resultado = await servicio.ObtenerComponentesPorIdsAsync(new List<Guid> { Guid.NewGuid() }, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("MENU", resultado[0].Codigo);
    }

    [Fact]
    public async Task ObtenerComponentePorCodigoAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        var respuesta = new ObtenerComponentePorCodigoRespuesta();

        mockCliente
            .Setup(x => x.ObtenerComponentePorCodigoAsync(
                It.IsAny<ObtenerComponentePorCodigoSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(CrearRespuestaGrpc(respuesta));

        var servicio = new ClienteGrpcMenu(mockCliente.Object, mockLogger.Object);
        var resultado = await servicio.ObtenerComponentePorCodigoAsync("ABC", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerComponentePorCodigoAsync_Exitoso_DeberiaRetornarComponente()
    {
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        var id = Guid.NewGuid();
        var respuesta = new ObtenerComponentePorCodigoRespuesta
        {
            Componente = new ComponenteUIGrpc
            {
                Id = id.ToString(),
                Codigo = "COMP",
                Nombre = "Componente",
                Orden = 2,
                EsVisible = true,
                Activo = true
            }
        };

        mockCliente
            .Setup(x => x.ObtenerComponentePorCodigoAsync(
                It.IsAny<ObtenerComponentePorCodigoSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(CrearRespuestaGrpc(respuesta));

        var servicio = new ClienteGrpcMenu(mockCliente.Object, mockLogger.Object);
        var resultado = await servicio.ObtenerComponentePorCodigoAsync("COMP", CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(id, resultado!.Id);
    }

    [Fact]
    public async Task ObtenerComponentePorCodigoAsync_ConRpcException_DeberiaLanzarInvalidOperationException()
    {
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        var rpcEx = new RpcException(new Status(StatusCode.Internal, "fallo"));

        mockCliente
            .Setup(x => x.ObtenerComponentePorCodigoAsync(
                It.IsAny<ObtenerComponentePorCodigoSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Throws(rpcEx);

        var servicio = new ClienteGrpcMenu(mockCliente.Object, mockLogger.Object);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerComponentePorCodigoAsync("COMP", CancellationToken.None));

        Assert.Equal(rpcEx, ex.InnerException);
    }

    [Fact]
    public async Task ObtenerComponentesPorIdsAsync_ConRpcException_DeberiaLanzarInvalidOperationException()
    {
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        var rpcEx = new RpcException(new Status(StatusCode.Internal, "fallo"));

        mockCliente
            .Setup(x => x.ObtenerComponentesAsync(
                It.IsAny<ObtenerComponentesSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Throws(rpcEx);

        var servicio = new ClienteGrpcMenu(mockCliente.Object, mockLogger.Object);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerComponentesPorIdsAsync(new List<Guid> { Guid.NewGuid() }, CancellationToken.None));

        Assert.Equal(rpcEx, ex.InnerException);
        mockLogger.Verify(x => x.Error("Error al comunicarse con menu-api vía gRPC", rpcEx), Times.Once);
    }

    private static AsyncUnaryCall<T> CrearRespuestaGrpc<T>(T respuesta)
    {
        return new AsyncUnaryCall<T>(
            Task.FromResult(respuesta),
            Task.FromResult(new Metadata()),
            () => Status.DefaultSuccess,
            () => new Metadata(),
            () => { });
    }
}
