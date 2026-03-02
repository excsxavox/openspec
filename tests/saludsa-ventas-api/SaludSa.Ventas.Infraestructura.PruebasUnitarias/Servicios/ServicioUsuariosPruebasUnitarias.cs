using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// CallInvoker de prueba para instanciar UsuariosGrpcClient en tests sin llamadas reales.
/// </summary>
internal sealed class CallInvokerStub : CallInvoker
{
    public override TResponse BlockingUnaryCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string? host, CallOptions options, TRequest request) =>
        throw new NotSupportedException("Solo para pruebas con IUsuariosGrpcClient");

    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string? host, CallOptions options, TRequest request) =>
        throw new NotSupportedException("Solo para pruebas con IUsuariosGrpcClient");

    public override AsyncClientStreamingCall<TRequest, TResponse> AsyncClientStreamingCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string? host, CallOptions options) =>
        throw new NotSupportedException("Solo para pruebas con IUsuariosGrpcClient");

    public override AsyncServerStreamingCall<TResponse> AsyncServerStreamingCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string? host, CallOptions options, TRequest request) =>
        throw new NotSupportedException("Solo para pruebas con IUsuariosGrpcClient");

    public override AsyncDuplexStreamingCall<TRequest, TResponse> AsyncDuplexStreamingCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string? host, CallOptions options) =>
        throw new NotSupportedException("Solo para pruebas con IUsuariosGrpcClient");
}

/// <summary>
/// Pruebas unitarias para <see cref="ServicioUsuarios"/>.
/// </summary>
public class ServicioUsuariosPruebasUnitarias
{
    private readonly Mock<IUsuariosGrpcClient> _mockUsuariosGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ServicioUsuarios _servicio;

    public ServicioUsuariosPruebasUnitarias()
    {
        _mockUsuariosGrpcClient = new Mock<IUsuariosGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        var clientDirecto = new SaludSa.Compartido.Grpc.Usuarios.UsuariosGrpc.UsuariosGrpcClient(new CallInvokerStub());
        _servicio = new ServicioUsuarios(_mockUsuariosGrpcClient.Object, clientDirecto, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConUsuariosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var clientDirecto = new SaludSa.Compartido.Grpc.Usuarios.UsuariosGrpc.UsuariosGrpcClient(new CallInvokerStub());
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioUsuarios(null!, clientDirecto, _mockLogger.Object));
        Assert.Equal("usuariosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConUsuariosGrpcClientDirectoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioUsuarios(_mockUsuariosGrpcClient.Object, null!, _mockLogger.Object));
        Assert.Equal("usuariosGrpcClientDirecto", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerNombreZonaAsync_CuandoGrpcRetornaZona_DeberiaRetornarNombreZona()
    {
        var idZona = Guid.NewGuid();
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerZonaPorIdAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ZonaRespuestaDto(idZona, Guid.NewGuid(), null, "Region", "Zona Norte", "Norte", 1, true));

        var resultado = await _servicio.ObtenerNombreZonaAsync(idZona, null, CancellationToken.None);

        Assert.Equal("Zona Norte", resultado);
    }

    [Fact]
    public async Task ObtenerNombreLugarAsync_CuandoGrpcRetornaLugar_DeberiaRetornarNombreLugar()
    {
        var idLugar = Guid.NewGuid();
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerLugarPorIdAsync(idLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LugarRespuestaDto(idLugar, Guid.NewGuid(), Guid.NewGuid(), null, "COD", "Sucursal Centro", true, 1));

        var resultado = await _servicio.ObtenerNombreLugarAsync(idLugar, null, CancellationToken.None);

        Assert.Equal("Sucursal Centro", resultado);
    }

    [Fact]
    public async Task ObtenerNombresZonasAsync_ConListaVacia_DeberiaRetornarDiccionarioVacio()
    {
        var resultado = await _servicio.ObtenerNombresZonasAsync(Array.Empty<Guid>(), null, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerNombresZonasAsync_ConIdsValidos_DeberiaRetornarNombres()
    {
        var idZona1 = Guid.NewGuid();
        var idZona2 = Guid.NewGuid();
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerZonaPorIdAsync(idZona1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ZonaRespuestaDto(idZona1, Guid.NewGuid(), null, "Tipo", "Zona A", "Ruta", 1, true));
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerZonaPorIdAsync(idZona2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ZonaRespuestaDto(idZona2, Guid.NewGuid(), null, "Tipo", "Zona B", "Ruta", 1, true));

        var resultado = await _servicio.ObtenerNombresZonasAsync(new[] { idZona1, idZona2 }, null, CancellationToken.None);

        Assert.Equal(2, resultado.Count);
        Assert.Equal("Zona A", resultado[idZona1]);
        Assert.Equal("Zona B", resultado[idZona2]);
    }

    [Fact]
    public async Task ObtenerNombresLugaresAsync_ConListaVacia_DeberiaRetornarDiccionarioVacio()
    {
        var resultado = await _servicio.ObtenerNombresLugaresAsync(Array.Empty<Guid>(), null, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerNombresLugaresAsync_ConIdsValidos_DeberiaRetornarNombres()
    {
        var idLugar = Guid.NewGuid();
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerLugarPorIdAsync(idLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LugarRespuestaDto(idLugar, Guid.NewGuid(), Guid.NewGuid(), null, "COD", "Lugar Test", true, 1));

        var resultado = await _servicio.ObtenerNombresLugaresAsync(new[] { idLugar }, null, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("Lugar Test", resultado[idLugar]);
    }

    [Fact]
    public async Task ObtenerIdAffinityPorCompaniaAsync_CuandoGrpcRetornaDatos_DeberiaRetornarTupla()
    {
        var idCompania = Guid.NewGuid();
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerIdAffinityPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((100, true, "Compañía Test", "https://logo.url"));

        var (idAffinity, encontrado) = await _servicio.ObtenerIdAffinityPorCompaniaAsync(idCompania, CancellationToken.None);

        Assert.True(encontrado);
        Assert.Equal(100, idAffinity);
    }

    [Fact]
    public async Task ObtenerContextoZonaUsuarioAsync_CuandoGrpcRetornaContexto_DeberiaRetornarDto()
    {
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idsZonas = new[] { idZona, Guid.NewGuid() };
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerContextoZonaUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContextoZonaUsuarioDto(idZona, false, idsZonas));

        var resultado = await _servicio.ObtenerContextoZonaUsuarioAsync(idUsuario, CancellationToken.None);

        Assert.Equal(idZona, resultado.IdZona);
        Assert.False(resultado.EsUltimoNivel);
        Assert.Equal(2, resultado.IdsZonasVisibles.Count);
    }

    [Fact]
    public async Task ObtenerInformacionUsuariosAsync_ConListaVacia_DeberiaRetornarDiccionarioVacio()
    {
        var resultado = await _servicio.ObtenerInformacionUsuariosAsync(
            Array.Empty<Guid>(), null, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerNombresZonasAsync_ConSoloGuidEmpty_DeberiaRetornarDiccionarioVacio()
    {
        var resultado = await _servicio.ObtenerNombresZonasAsync(new[] { Guid.Empty }, null, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerNombreZonaAsync_CuandoGrpcLanzaExcepcion_DeberiaRegistrarErrorYLanzar()
    {
        var idZona = Guid.NewGuid();
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerZonaPorIdAsync(idZona, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("gRPC no disponible"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _servicio.ObtenerNombreZonaAsync(idZona, null, CancellationToken.None));

        Assert.Contains("gRPC no disponible", ex.Message);
        _mockLogger.Verify(
            x => x.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerIdsLugaresIncluyendoHijosAsync_DeberiaDelegarEnGrpcYRetornarIds()
    {
        var idLugar = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idsEsperados = new[] { idLugar, Guid.NewGuid() };
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerIdsLugaresIncluyendoHijosAsync(idLugar, idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(idsEsperados);

        var resultado = await _servicio.ObtenerIdsLugaresIncluyendoHijosAsync(idLugar, idCompania, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        Assert.Contains(idLugar, resultado);
    }

    [Fact]
    public async Task FiltrarUsuariosPorCompaniaYLugaresAsync_ConListaVacia_DeberiaRetornarListaVacia()
    {
        var resultado = await _servicio.FiltrarUsuariosPorCompaniaYLugaresAsync(
            Guid.NewGuid(),
            Array.Empty<Guid>(),
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockUsuariosGrpcClient.Verify(
            c => c.FiltrarUsuariosPorCompaniaYZonificacionAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task FiltrarUsuariosPorCompaniaYLugaresAsync_ConLugaresValidos_DeberiaRetornarIdsUsuarios()
    {
        var idTenant = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var idUsuario = Guid.NewGuid();
        var usuariosRespuesta = new[]
        {
            new UsuarioJerarquiaRespuestaDto(IdUsuario: idUsuario, IdAffinity: null, Nombres: "Usuario Test", Apellidos: "U001")
        };
        _mockUsuariosGrpcClient
            .Setup(c => c.FiltrarUsuariosPorCompaniaYZonificacionAsync(
                idTenant,
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuariosRespuesta);

        var resultado = await _servicio.FiltrarUsuariosPorCompaniaYLugaresAsync(
            idTenant,
            new[] { idLugar },
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(idUsuario, resultado[0]);
    }

    [Fact]
    public async Task ObtenerZonasConRutaAsync_ConListaVacia_DeberiaRetornarDiccionarioVacio()
    {
        var resultado = await _servicio.ObtenerZonasConRutaAsync(
            Array.Empty<Guid>(),
            null,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }
}
