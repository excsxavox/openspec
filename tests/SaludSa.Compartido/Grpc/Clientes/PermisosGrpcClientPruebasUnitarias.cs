using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Permisos;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="PermisosGrpcClient"/>.
/// </summary>
public class PermisosGrpcClientPruebasUnitarias
{
    private readonly Mock<PermisosGrpc.PermisosGrpcClient> _mockClienteGrpc;
    private readonly Mock<SaludSa.Compartido.Logging.Abstractions.ILoggerPort> _mockLogger;
    private readonly PermisosGrpcClient _cliente;

    public PermisosGrpcClientPruebasUnitarias()
    {
        _mockClienteGrpc = new Mock<PermisosGrpc.PermisosGrpcClient>();
        _mockLogger = new Mock<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>();
        _cliente = new PermisosGrpcClient(_mockClienteGrpc.Object, _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PermisosGrpcClient(null!, _mockLogger.Object));
        Assert.Equal("grpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PermisosGrpcClient(_mockClienteGrpc.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var cliente = new PermisosGrpcClient(_mockClienteGrpc.Object, _mockLogger.Object);
        Assert.NotNull(cliente);
    }

    #endregion

    #region ValidarPermisoAsync

    [Fact]
    public async Task ValidarPermisoAsync_Exitoso_DeberiaRetornarResultadoConPermitidoTrue()
    {
        var idUsuario = Guid.NewGuid();
        const string rutaApi = "/api/recurso";
        const string metodoHttp = "GET";
        var respuestaGrpc = new ValidarPermisoResponse
        {
            Permitido = true,
            Mensaje = "Permitido"
        };

        _mockClienteGrpc
            .Setup(c => c.ValidarPermisoAsync(
                It.IsAny<ValidarPermisoRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ValidarPermisoResponse>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ValidarPermisoAsync(idUsuario, rutaApi, metodoHttp);

        Assert.NotNull(resultado);
        Assert.True(resultado.Permitido);
        Assert.Equal("Permitido", resultado.Mensaje);
    }

    [Fact]
    public async Task ValidarPermisoAsync_ConExcepcion_DeberiaRetornarPermitidoFalseYLoggear()
    {
        var idUsuario = Guid.NewGuid();
        const string rutaApi = "/api/recurso";
        var excepcion = new RpcException(new Status(StatusCode.Unavailable, "Servicio no disponible"));

        _mockClienteGrpc
            .Setup(c => c.ValidarPermisoAsync(
                It.IsAny<ValidarPermisoRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ValidarPermisoResponse>(
                Task.FromException<ValidarPermisoResponse>(excepcion),
                Task.FromResult(new Metadata()),
                () => excepcion.Status,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ValidarPermisoAsync(idUsuario, rutaApi, "GET");

        Assert.NotNull(resultado);
        Assert.False(resultado.Permitido);
        Assert.Equal("Error al validar permiso", resultado.Mensaje);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains(idUsuario.ToString()) && s.Contains(rutaApi)),
                It.Is<Exception>(e => e == excepcion)),
            Times.Once);
    }

    #endregion

    #region ObtenerPermisosUsuarioAsync

    [Fact]
    public async Task ObtenerPermisosUsuarioAsync_Exitoso_DeberiaRetornarListaDePermisos()
    {
        var idUsuario = Guid.NewGuid();
        var permisoId = Guid.NewGuid();
        var respuestaGrpc = new ObtenerPermisosUsuarioResponse();
        respuestaGrpc.Permisos.Add(new PermisoGrpc
        {
            IdPermiso = permisoId.ToString(),
            CodigoRecurso = "REC",
            NombreRecurso = "Recurso",
            CodigoAccion = "READ",
            NombreAccion = "Leer",
            Api = "/api/rec",
            DescripcionPermiso = "Desc",
            Activo = true,
            SoloRequiereAutenticacion = false
        });

        _mockClienteGrpc
            .Setup(c => c.ObtenerPermisosUsuarioAsync(
                It.IsAny<ObtenerPermisosUsuarioRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerPermisosUsuarioResponse>(
                Task.FromResult(respuestaGrpc),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerPermisosUsuarioAsync(idUsuario);

        Assert.NotNull(resultado);
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(permisoId, lista[0].IdPermiso);
        Assert.Equal("REC", lista[0].CodigoRecurso);
    }

    [Fact]
    public async Task ObtenerPermisosUsuarioAsync_ConExcepcion_DeberiaRetornarListaVaciaYLoggear()
    {
        var idUsuario = Guid.NewGuid();
        var excepcion = new InvalidOperationException("Error de red");

        _mockClienteGrpc
            .Setup(c => c.ObtenerPermisosUsuarioAsync(
                It.IsAny<ObtenerPermisosUsuarioRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerPermisosUsuarioResponse>(
                Task.FromException<ObtenerPermisosUsuarioResponse>(excepcion),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerPermisosUsuarioAsync(idUsuario);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains(idUsuario.ToString())),
                It.Is<Exception>(e => e == excepcion)),
            Times.Once);
    }

    #endregion
}
