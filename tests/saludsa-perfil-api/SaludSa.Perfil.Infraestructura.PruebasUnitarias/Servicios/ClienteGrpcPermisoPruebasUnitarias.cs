using Grpc.Core;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Perfil.Infraestructura.Servicios;

namespace SaludSa.Perfil.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ClienteGrpcPermiso"/>.
/// </summary>
public class ClienteGrpcPermisoPruebasUnitarias
{
    [Fact]
    public async Task ObtenerPermisosPorIdsAsync_Exitoso_DeberiaRetornarPermisos()
    {
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        var respuesta = new ObtenerPermisosPorIdsRespuesta();
        respuesta.Permisos.Add(new PermisoGrpc
        {
            IdPermiso = Guid.NewGuid().ToString(),
            CodigoRecurso = "REC",
            NombreRecurso = "Recurso",
            CodigoAccion = "VER",
            NombreAccion = "Ver",
            Activo = true
        });

        mockCliente
            .Setup(x => x.ObtenerPermisosPorIdsAsync(
                It.IsAny<ObtenerPermisosPorIdsSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(CrearRespuestaGrpc(respuesta));

        var servicio = new ClienteGrpcPermiso(mockCliente.Object, mockLogger.Object);
        var resultado = await servicio.ObtenerPermisosPorIdsAsync(new List<Guid> { Guid.NewGuid() }, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("REC", resultado[0].CodigoRecurso);
    }

    [Fact]
    public async Task ObtenerPermisosPorComponenteAsync_ConPermisoNull_DeberiaRetornarListaVacia()
    {
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        var respuesta = new ObtenerPermisosPorComponenteRespuesta();
        respuesta.Permisos.Add(new ComponenteUiPermisoGrpc
        {
            IdComponenteUiPermiso = Guid.NewGuid().ToString(),
            IdComponenteUi = Guid.NewGuid().ToString(),
            IdPermiso = Guid.NewGuid().ToString(),
            Permitido = true,
            Activo = true,
            Permiso = null
        });

        mockCliente
            .Setup(x => x.ObtenerPermisosPorComponenteAsync(
                It.IsAny<ObtenerPermisosPorComponenteSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(CrearRespuestaGrpc(respuesta));

        var servicio = new ClienteGrpcPermiso(mockCliente.Object, mockLogger.Object);
        var resultado = await servicio.ObtenerPermisosPorComponenteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Empty(resultado);
        mockLogger.Verify(x => x.Error("Error inesperado al obtener permisos del componente", It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public async Task ObtenerPermisosPorIdsAsync_ConRpcException_DeberiaRetornarListaVacia()
    {
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        var rpcEx = new RpcException(new Status(StatusCode.Internal, "fallo"));

        mockCliente
            .Setup(x => x.ObtenerPermisosPorIdsAsync(
                It.IsAny<ObtenerPermisosPorIdsSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Throws(rpcEx);

        var servicio = new ClienteGrpcPermiso(mockCliente.Object, mockLogger.Object);
        var resultado = await servicio.ObtenerPermisosPorIdsAsync(new List<Guid> { Guid.NewGuid() }, CancellationToken.None);

        Assert.Empty(resultado);
        mockLogger.Verify(x => x.Error(It.Is<string>(s => s.Contains("Error gRPC al obtener permisos")), rpcEx), Times.Once);
    }

    [Fact]
    public async Task ObtenerPermisosPorComponenteAsync_Exitoso_DeberiaMapearRespuesta()
    {
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        var idComponente = Guid.NewGuid();
        var idPermiso = Guid.NewGuid();

        var respuesta = new ObtenerPermisosPorComponenteRespuesta();
        respuesta.Permisos.Add(new ComponenteUiPermisoGrpc
        {
            IdComponenteUiPermiso = Guid.NewGuid().ToString(),
            IdComponenteUi = idComponente.ToString(),
            IdPermiso = idPermiso.ToString(),
            Permitido = true,
            Activo = true,
            Permiso = new PermisoGrpc
            {
                IdPermiso = idPermiso.ToString(),
                CodigoRecurso = "REC",
                NombreRecurso = "Recurso",
                CodigoAccion = "VER",
                NombreAccion = "Ver",
                Activo = true
            }
        });

        mockCliente
            .Setup(x => x.ObtenerPermisosPorComponenteAsync(
                It.IsAny<ObtenerPermisosPorComponenteSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(CrearRespuestaGrpc(respuesta));

        var servicio = new ClienteGrpcPermiso(mockCliente.Object, mockLogger.Object);
        var resultado = await servicio.ObtenerPermisosPorComponenteAsync(idComponente, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal(idPermiso, resultado[0].IdPermiso);
    }

    [Fact]
    public async Task ObtenerPermisosPorComponenteAsync_ConRpcException_DeberiaRetornarListaVacia()
    {
        var mockCliente = new Mock<MenuGrpc.MenuGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        var rpcEx = new RpcException(new Status(StatusCode.Unavailable, "sin servicio"));

        mockCliente
            .Setup(x => x.ObtenerPermisosPorComponenteAsync(
                It.IsAny<ObtenerPermisosPorComponenteSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Throws(rpcEx);

        var servicio = new ClienteGrpcPermiso(mockCliente.Object, mockLogger.Object);
        var resultado = await servicio.ObtenerPermisosPorComponenteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Empty(resultado);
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
