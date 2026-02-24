using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Perfil;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerNombrePerfilPorUsuarioGrpc"/>.
/// </summary>
public class ObtenerNombrePerfilPorUsuarioGrpcPruebasUnitarias
{
    private readonly Mock<PerfilGrpc.PerfilGrpcClient> _mockCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerNombrePerfilPorUsuarioGrpc _servicio;

    public ObtenerNombrePerfilPorUsuarioGrpcPruebasUnitarias()
    {
        _mockCliente = new Mock<PerfilGrpc.PerfilGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        _servicio = new ObtenerNombrePerfilPorUsuarioGrpc(_mockCliente.Object, _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombrePerfilPorUsuarioGrpc(null!, _mockLogger.Object));
        Assert.Equal("client", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombrePerfilPorUsuarioGrpc(_mockCliente.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerNombrePerfilAsync

    [Fact]
    public async Task ObtenerNombrePerfilAsync_ConRespuestaValida_DeberiaRetornarNombrePerfil()
    {
        var idUsuario = Guid.NewGuid();
        const string nombrePerfilEsperado = "Administrador";
        var respuesta = new PerfilRespuestaGrpc
        {
            NombrePerfil = nombrePerfilEsperado
        };

        _mockCliente
            .Setup(c => c.ObtenerPerfilActivoPorUsuarioAsync(
                It.IsAny<ObtenerPerfilActivoPorUsuarioSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<PerfilRespuestaGrpc>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _servicio.ObtenerNombrePerfilAsync(idUsuario);

        Assert.Equal(nombrePerfilEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerNombrePerfilAsync_ConStatusCodeNotFound_DeberiaRetornarNull()
    {
        var idUsuario = Guid.NewGuid();
        var rpcEx = new RpcException(new Status(StatusCode.NotFound, "No encontrado"));

        _mockCliente
            .Setup(c => c.ObtenerPerfilActivoPorUsuarioAsync(
                It.IsAny<ObtenerPerfilActivoPorUsuarioSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<PerfilRespuestaGrpc>(
                Task.FromException<PerfilRespuestaGrpc>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var resultado = await _servicio.ObtenerNombrePerfilAsync(idUsuario);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombrePerfilAsync_ConExcepcionGenerica_DeberiaLoggearYRetornarNull()
    {
        var idUsuario = Guid.NewGuid();
        var excepcion = new InvalidOperationException("Error inesperado");

        _mockCliente
            .Setup(c => c.ObtenerPerfilActivoPorUsuarioAsync(
                It.IsAny<ObtenerPerfilActivoPorUsuarioSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<PerfilRespuestaGrpc>(
                Task.FromException<PerfilRespuestaGrpc>(excepcion),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _servicio.ObtenerNombrePerfilAsync(idUsuario);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al obtener nombre de perfil")),
                It.Is<Exception>(e => e == excepcion),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdUsuario"))),
            Times.Once);
    }

    #endregion
}
