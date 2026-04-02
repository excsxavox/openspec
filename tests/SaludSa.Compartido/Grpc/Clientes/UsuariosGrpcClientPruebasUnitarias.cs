using Grpc.Core;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Usuarios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="UsuariosGrpcClient"/>.
/// </summary>
public class UsuariosGrpcClientPruebasUnitarias
{
    private readonly Mock<UsuariosGrpc.UsuariosGrpcClient> _mockCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly UsuariosGrpcClient _cliente;

    public UsuariosGrpcClientPruebasUnitarias()
    {
        _mockCliente = new Mock<UsuariosGrpc.UsuariosGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        _cliente = new UsuariosGrpcClient(_mockCliente.Object, _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new UsuariosGrpcClient(null!, _mockLogger.Object));
        Assert.Equal("cliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new UsuariosGrpcClient(_mockCliente.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerLugarPorIdAsync

    [Fact]
    public async Task ObtenerLugarPorIdAsync_ConRespuestaValida_DeberiaRetornarLugarRespuestaDto()
    {
        var idLugar = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var respuesta = new LugarRespuestaGrpc
        {
            IdLugar = idLugar.ToString(),
            IdCompania = idCompania.ToString(),
            IdZona = idZona.ToString(),
            IdLugarPadre = "",
            CodigoLugar = "L001",
            NombreLugar = "Sucursal Centro",
            Activo = true,
            IdAffinity = 100
        };

        _mockCliente
            .Setup(c => c.ObtenerLugarPorIdAsync(
                It.IsAny<ObtenerLugarPorIdSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<LugarRespuestaGrpc>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerLugarPorIdAsync(idLugar);

        Assert.NotNull(resultado);
        Assert.Equal(idLugar, resultado.IdLugar);
        Assert.Equal(idCompania, resultado.IdCompania);
        Assert.Equal(idZona, resultado.IdZona);
        Assert.Equal("L001", resultado.CodigoLugar);
        Assert.Equal("Sucursal Centro", resultado.NombreLugar);
        Assert.True(resultado.Activo);
        Assert.Equal(100, resultado.IdAffinity);
    }

    #endregion

    #region ObtenerZonaPorIdAsync

    [Fact]
    public async Task ObtenerZonaPorIdAsync_ConRespuestaValida_DeberiaRetornarZonaRespuestaDto()
    {
        var idZona = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var respuesta = new ZonaRespuestaGrpc
        {
            IdZona = idZona.ToString(),
            IdCompania = idCompania.ToString(),
            IdZonaPadre = "",
            TipoZona = "Región",
            NombreZona = "Norte",
            RutaZona = "/norte",
            Nivel = 1,
            Activo = true
        };

        _mockCliente
            .Setup(c => c.ObtenerZonaPorIdAsync(
                It.IsAny<ObtenerZonaPorIdSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ZonaRespuestaGrpc>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerZonaPorIdAsync(idZona);

        Assert.NotNull(resultado);
        Assert.Equal(idZona, resultado.IdZona);
        Assert.Equal(idCompania, resultado.IdCompania);
        Assert.Equal("Norte", resultado.NombreZona);
        Assert.True(resultado.Activo);
    }

    [Fact]
    public async Task ObtenerZonaPorIdAsync_ConRpcException_DeberiaLoggearYPropagar()
    {
        var idZona = Guid.NewGuid();
        var rpcEx = new RpcException(new Status(StatusCode.NotFound, "No encontrado"));

        _mockCliente
            .Setup(c => c.ObtenerZonaPorIdAsync(
                It.IsAny<ObtenerZonaPorIdSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ZonaRespuestaGrpc>(
                Task.FromException<ZonaRespuestaGrpc>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _cliente.ObtenerZonaPorIdAsync(idZona));

        Assert.Same(rpcEx, ex.InnerException);
        var inner = Assert.IsType<RpcException>(ex.InnerException);
        Assert.Equal(StatusCode.NotFound, inner.StatusCode);

        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al obtener zona por ID",
                It.Is<Exception>(e => e == rpcEx),
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("IdZona") && d.ContainsKey("Status"))),
            Times.Once);
    }

    #endregion

    #region ObtenerNombreLugarPorIdAffinityAsync / ObtenerNombreZonaPorIdAffinityAsync

    [Fact]
    public async Task ObtenerNombreLugarPorIdAffinityAsync_ConIdAffinityCeroONegativo_DeberiaRetornarNull()
    {
        Assert.Null(await _cliente.ObtenerNombreLugarPorIdAffinityAsync(0));
        Assert.Null(await _cliente.ObtenerNombreLugarPorIdAffinityAsync(-1));
    }

    [Fact]
    public async Task ObtenerNombreLugarPorIdAffinityAsync_ConRespuestaValida_DeberiaRetornarNombre()
    {
        const string nombreEsperado = "Sucursal Test";
        var respuesta = new LugarRespuestaGrpc { NombreLugar = nombreEsperado };

        _mockCliente
            .Setup(c => c.ObtenerLugarPorIdAffinityAsync(
                It.IsAny<ObtenerLugarPorIdAffinitySolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<LugarRespuestaGrpc>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerNombreLugarPorIdAffinityAsync(1);

        Assert.Equal(nombreEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerNombreZonaPorIdAffinityAsync_ConIdAffinityCeroONegativo_DeberiaRetornarNull()
    {
        Assert.Null(await _cliente.ObtenerNombreZonaPorIdAffinityAsync(0));
        Assert.Null(await _cliente.ObtenerNombreZonaPorIdAffinityAsync(-1));
    }

    [Fact]
    public async Task ObtenerNombreZonaPorIdAffinityAsync_ConRespuestaValida_DeberiaRetornarNombre()
    {
        const string nombreEsperado = "Zona Norte";
        var respuesta = new ZonaRespuestaGrpc { NombreZona = nombreEsperado };

        _mockCliente
            .Setup(c => c.ObtenerZonaPorIdAffinityAsync(
                It.IsAny<ObtenerZonaPorIdAffinitySolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ZonaRespuestaGrpc>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerNombreZonaPorIdAffinityAsync(1);

        Assert.Equal(nombreEsperado, resultado);
    }

    #endregion

    #region ObtenerContextoZonaUsuarioAsync

    [Fact]
    public async Task ObtenerContextoZonaUsuarioAsync_ConRespuestaValida_DeberiaRetornarContexto()
    {
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var respuesta = new ObtenerContextoZonaUsuarioRespuesta
        {
            IdZona = idZona.ToString(),
            EsUltimoNivel = true
        };
        respuesta.IdsZonasVisibles.Add(idZona.ToString());

        _mockCliente
            .Setup(c => c.ObtenerContextoZonaUsuarioAsync(
                It.IsAny<ObtenerContextoZonaUsuarioSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerContextoZonaUsuarioRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerContextoZonaUsuarioAsync(idUsuario);

        Assert.NotNull(resultado);
        Assert.Equal(idZona, resultado.IdZona);
        Assert.True(resultado.EsUltimoNivel);
        Assert.Single(resultado.IdsZonasVisibles);
    }

    #endregion

    #region ObtenerIdAffinityPorCompaniaAsync

    [Fact]
    public async Task ObtenerIdAffinityPorCompaniaAsync_ConRespuestaValida_DeberiaRetornarTupla()
    {
        var idCompania = Guid.NewGuid();
        var idTenantEsperado = Guid.Parse("a1b2c3d4-e5f6-4789-a012-3456789abcde");
        var respuesta = new ObtenerIdAffinityPorCompaniaRespuesta
        {
            IdAffinity = 42,
            Encontrado = true,
            NombreCompania = "Test SA",
            LogoUrl = "https://logo.png",
            NombreCarpetaBlob = "carpeta-blob",
            IdTenant = idTenantEsperado.ToString()
        };

        _mockCliente
            .Setup(c => c.ObtenerIdAffinityPorCompaniaAsync(
                It.IsAny<ObtenerIdAffinityPorCompaniaSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerIdAffinityPorCompaniaRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var (idAffinity, encontrado, nombreCompania, logoUrl, nombreCarpetaBlob, idTenant) =
            await _cliente.ObtenerIdAffinityPorCompaniaAsync(idCompania);

        Assert.Equal(42, idAffinity);
        Assert.True(encontrado);
        Assert.Equal("Test SA", nombreCompania);
        Assert.Equal("https://logo.png", logoUrl);
        Assert.Equal("carpeta-blob", nombreCarpetaBlob);
        Assert.Equal(idTenantEsperado, idTenant);
    }

    #endregion

    #region ObtenerLogoUrlPorIdAffinityAsync

    [Fact]
    public async Task ObtenerLogoUrlPorIdAffinityAsync_ConRespuestaValida_DeberiaRetornarTupla()
    {
        const int idAffinity = 10;
        var idTenantEsperado = Guid.Parse("a1b2c3d4-e5f6-4789-a012-3456789abcde");
        var respuesta = new ObtenerLogoUrlPorIdAffinityRespuesta
        {
            Encontrado = true,
            NombreCompania = "Compañía",
            LogoUrl = "https://logo.url",
            IdTenant = idTenantEsperado.ToString()
        };

        _mockCliente
            .Setup(c => c.ObtenerLogoUrlPorIdAffinityAsync(
                It.IsAny<ObtenerLogoUrlPorIdAffinitySolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<ObtenerLogoUrlPorIdAffinityRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var (encontrado, nombreCompania, logoUrl, idTenant) =
            await _cliente.ObtenerLogoUrlPorIdAffinityAsync(idAffinity);

        Assert.True(encontrado);
        Assert.Equal("Compañía", nombreCompania);
        Assert.Equal("https://logo.url", logoUrl);
        Assert.Equal(idTenantEsperado, idTenant);
    }

    #endregion
}
