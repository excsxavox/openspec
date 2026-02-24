using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Permisos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="PermisosGrpcClient"/>.
/// </summary>
public class PermisosGrpcClientPruebasUnitarias
{
    private readonly Mock<PermisosGrpc.PermisosGrpcClient> _mockCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly PermisosGrpcClient _cliente;

    public PermisosGrpcClientPruebasUnitarias()
    {
        _mockCliente = new Mock<PermisosGrpc.PermisosGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        _cliente = new PermisosGrpcClient(_mockCliente.Object, _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PermisosGrpcClient(null!, _mockLogger.Object));
        Assert.Equal("grpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PermisosGrpcClient(_mockCliente.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    #endregion

    #region ValidarPermisoAsync

    [Fact]
    public async Task ValidarPermisoAsync_ConRespuestaPermitido_DeberiaRetornarPermitidoTrue()
    {
        var idUsuario = Guid.NewGuid();
        const string rutaApi = "/api/ventas";
        const string metodoHttp = "GET";
        var respuesta = new ValidarPermisoResponse
        {
            Permitido = true,
            Mensaje = "OK"
        };

        _mockCliente
            .Setup(c => c.ValidarPermisoAsync(
                It.IsAny<ValidarPermisoRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ValidarPermisoResponse>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ValidarPermisoAsync(idUsuario, rutaApi, metodoHttp);

        Assert.True(resultado.Permitido);
        Assert.Equal("OK", resultado.Mensaje);
    }

    [Fact]
    public async Task ValidarPermisoAsync_ConExcepcion_DeberiaRetornarPermitidoFalseYLoggear()
    {
        var idUsuario = Guid.NewGuid();
        const string rutaApi = "/api/ventas";
        var excepcion = new RpcException(new Status(StatusCode.Unavailable, "Servicio no disponible"));

        _mockCliente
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

        Assert.False(resultado.Permitido);
        Assert.Equal("Error al validar permiso", resultado.Mensaje);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al validar permiso") && s.Contains(rutaApi)),
                It.Is<Exception>(e => e == excepcion)),
            Times.Once);
    }

    #endregion

    #region ObtenerPermisosUsuarioAsync

    [Fact]
    public async Task ObtenerPermisosUsuarioAsync_ConRespuestaValida_DeberiaRetornarListaPermisos()
    {
        var idUsuario = Guid.NewGuid();
        var idPermiso = Guid.NewGuid();
        var respuesta = new ObtenerPermisosUsuarioResponse();
        respuesta.Permisos.Add(new PermisoGrpc
        {
            IdPermiso = idPermiso.ToString(),
            CodigoRecurso = "VENTAS",
            NombreRecurso = "Ventas",
            CodigoAccion = "CONSULTAR",
            NombreAccion = "Consultar",
            Api = "/api/ventas",
            DescripcionPermiso = "Ver ventas",
            Activo = true,
            SoloRequiereAutenticacion = false
        });

        _mockCliente
            .Setup(c => c.ObtenerPermisosUsuarioAsync(
                It.IsAny<ObtenerPermisosUsuarioRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerPermisosUsuarioResponse>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = (await _cliente.ObtenerPermisosUsuarioAsync(idUsuario)).ToList();

        Assert.Single(resultado);
        Assert.Equal(idPermiso, resultado[0].IdPermiso);
        Assert.Equal("VENTAS", resultado[0].CodigoRecurso);
        Assert.Equal("/api/ventas", resultado[0].API);
    }

    [Fact]
    public async Task ObtenerPermisosUsuarioAsync_ConExcepcion_DeberiaRetornarListaVaciaYLoggear()
    {
        var idUsuario = Guid.NewGuid();
        var excepcion = new InvalidOperationException("Error de red");

        _mockCliente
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

        var resultado = (await _cliente.ObtenerPermisosUsuarioAsync(idUsuario)).ToList();

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al obtener permisos") && s.Contains(idUsuario.ToString())),
                It.Is<Exception>(e => e == excepcion)),
            Times.Once);
    }

    #endregion
}
