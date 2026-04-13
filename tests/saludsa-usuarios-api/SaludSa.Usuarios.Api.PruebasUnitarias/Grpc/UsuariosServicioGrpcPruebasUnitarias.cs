using Grpc.Core;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.Grpc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using ContratosUsuario = SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using GrpcUsuarios = SaludSa.Compartido.Grpc.Usuarios;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.Grpc;

/// <summary>
/// Pruebas unitarias para <see cref="UsuariosServicioGrpc"/> (mapeo y códigos RpcException en rutas frecuentes).
/// </summary>
public class UsuariosServicioGrpcPruebasUnitarias
{
    private readonly Mock<IObtenerPorCorreoCasoDeUso> _mockObtenerPorCorreo = new();
    private readonly Mock<IObtenerUsuarioCasoDeUso> _mockObtenerUsuario = new();
    private readonly Mock<IObtenerUsuarioPorIdAffinityCasoDeUso> _mockObtenerUsuarioPorIdAffinity = new();
    private readonly Mock<IObtenerIdAffinityPorCompaniaCasoDeUso> _mockObtenerIdAffinityPorCompania = new();
    private readonly Mock<IActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso> _mockActualizarNombreCarpeta = new();
    private readonly Mock<IObtenerLogoUrlPorIdAffinityCasoDeUso> _mockObtenerLogoUrl = new();
    private readonly Mock<IObtenerLugarPorIdCasoDeUso> _mockObtenerLugarPorId = new();
    private readonly Mock<IObtenerLugarPorIdAffinityCasoDeUso> _mockObtenerLugarPorIdAffinity = new();
    private readonly Mock<IObtenerZonaPorIdCasoDeUso> _mockObtenerZonaPorId = new();
    private readonly Mock<IObtenerZonaPorIdAffinityCasoDeUso> _mockObtenerZonaPorIdAffinity = new();
    private readonly Mock<IObtenerContextoZonaUsuarioCasoDeUso> _mockObtenerContextoZonaUsuario = new();
    private readonly Mock<IObtenerIdsLugaresIncluyendoHijosCasoDeUso> _mockObtenerIdsLugaresHijos = new();
    private readonly Mock<IFiltrarUsuariosPorCompaniaYZonificacionCasoDeUso> _mockFiltrarUsuarios = new();
    private readonly Mock<ILoggerPort> _mockLogger = new();

    private UsuariosServicioGrpc CrearServicio()
    {
        var depUsuario = new DependenciasUsuarioGrpc(
            _mockObtenerPorCorreo.Object,
            _mockObtenerUsuario.Object,
            _mockObtenerUsuarioPorIdAffinity.Object);

        var depLugarZona = new DependenciasLugarYZonaGrpc(
            _mockObtenerLugarPorId.Object,
            _mockObtenerLugarPorIdAffinity.Object,
            _mockObtenerZonaPorId.Object,
            _mockObtenerZonaPorIdAffinity.Object,
            _mockObtenerContextoZonaUsuario.Object,
            _mockObtenerIdsLugaresHijos.Object);

        return new UsuariosServicioGrpc(
            depUsuario,
            _mockObtenerIdAffinityPorCompania.Object,
            _mockActualizarNombreCarpeta.Object,
            _mockObtenerLogoUrl.Object,
            depLugarZona,
            _mockFiltrarUsuarios.Object,
            _mockLogger.Object);
    }

    private static ServerCallContext CrearContexto()
    {
        return new ServerCallContextPruebas(CancellationToken.None);
    }

    private sealed class ServerCallContextPruebas : ServerCallContext
    {
        private readonly CancellationToken _cancellationToken;
        private readonly Metadata _responseTrailers = new();
        private Status _status;
        private WriteOptions? _writeOptions;

        public ServerCallContextPruebas(CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;
        }

        protected override string MethodCore => "test";
        protected override string HostCore => "localhost";
        protected override string PeerCore => "peer";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore => new();
        protected override CancellationToken CancellationTokenCore => _cancellationToken;
        protected override Metadata ResponseTrailersCore => _responseTrailers;
        protected override Status StatusCore
        {
            get => _status;
            set => _status = value;
        }

        protected override WriteOptions? WriteOptionsCore
        {
            get => _writeOptions;
            set => _writeOptions = value;
        }

        protected override AuthContext AuthContextCore => new("test", new Dictionary<string, List<AuthProperty>>());

        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options)
        {
            throw new NotSupportedException();
        }

        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders)
        {
            return Task.CompletedTask;
        }
    }

    private static ContratosUsuario.UsuarioRespuesta CrearUsuarioRespuestaDto(Guid idUsuario)
    {
        var idCompania = Guid.NewGuid();
        return new ContratosUsuario.UsuarioRespuesta(
            IdUsuario: idUsuario,
            Correo: "grpc@test.com",
            Nombre: "G",
            Apellido: "Rpc",
            NombreCompleto: "G Rpc",
            NombreUsuario: "grpc@test.com",
            Identificacion: "1",
            Tipo: TipoUsuario.Interno,
            TipoDescripcion: "Interno",
            IdCompania: idCompania,
            IdPerfil: null,
            Activo: true,
            FechaCreacion: DateTime.UtcNow,
            FechaModificacion: null,
            ZonaJerarquia: null,
            Lugares: new List<ContratosUsuario.LugarJerarquiaDto>(),
            TipoIdentificacion: null,
            CodigoIdentificacion: null,
            IdAffinity: 7);
    }

    [Fact]
    public async Task ObtenerPorCorreo_Exito_RetornaMapeoGrpc()
    {
        var idUsuario = Guid.NewGuid();
        var dto = CrearUsuarioRespuestaDto(idUsuario);
        _mockObtenerPorCorreo
            .Setup(x => x.EjecutarAsync(It.IsAny<ContratosUsuario.ObtenerPorCorreoSolicitud>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var servicio = CrearServicio();
        var request = new GrpcUsuarios.ObtenerPorCorreoSolicitud { Correo = "grpc@test.com" };

        var respuesta = await servicio.ObtenerPorCorreo(request, CrearContexto());

        Assert.Equal(idUsuario.ToString(), respuesta.IdUsuario);
        Assert.Equal("grpc@test.com", respuesta.Correo);
        Assert.Equal(7, respuesta.IdAffinity);
        Assert.True(respuesta.EsActivo);
    }

    [Fact]
    public async Task ObtenerPorCorreo_Error_RetornaRpcNotFound()
    {
        _mockObtenerPorCorreo
            .Setup(x => x.EjecutarAsync(It.IsAny<ContratosUsuario.ObtenerPorCorreoSolicitud>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo"));

        var servicio = CrearServicio();
        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ObtenerPorCorreo(new GrpcUsuarios.ObtenerPorCorreoSolicitud { Correo = "x" }, CrearContexto()));

        Assert.Equal(StatusCode.NotFound, ex.StatusCode);
        _mockLogger.Verify(l => l.Error("Error al obtener usuario por correo", It.IsAny<InvalidOperationException>()), Times.Once);
    }

    [Fact]
    public async Task ObtenerPorId_IdInvalido_RetornaRpcNotFound()
    {
        var servicio = CrearServicio();
        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ObtenerPorId(new GrpcUsuarios.ObtenerPorIdSolicitud { IdUsuario = "no-es-guid" }, CrearContexto()));

        Assert.Equal(StatusCode.NotFound, ex.StatusCode);
    }

    [Fact]
    public async Task ObtenerPorId_Exito_RetornaMapeoGrpc()
    {
        var idUsuario = Guid.NewGuid();
        var dto = CrearUsuarioRespuestaDto(idUsuario);
        _mockObtenerUsuario
            .Setup(x => x.EjecutarAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var servicio = CrearServicio();
        var respuesta = await servicio.ObtenerPorId(
            new GrpcUsuarios.ObtenerPorIdSolicitud { IdUsuario = idUsuario.ToString() },
            CrearContexto());

        Assert.Equal(idUsuario.ToString(), respuesta.IdUsuario);
        Assert.Equal((int)TipoUsuario.Interno, respuesta.Tipo);
    }

    [Fact]
    public async Task ObtenerUsuarioPorIdAffinity_SinUsuario_RetornaRpcNotFound()
    {
        _mockObtenerUsuarioPorIdAffinity
            .Setup(x => x.EjecutarAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Usuario?)null);

        var servicio = CrearServicio();
        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ObtenerUsuarioPorIdAffinity(new GrpcUsuarios.ObtenerUsuarioPorIdAffinitySolicitud { IdAffinity = 5 }, CrearContexto()));

        Assert.Equal(StatusCode.NotFound, ex.StatusCode);
        Assert.Contains("IdAffinity", ex.Status.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ObtenerUsuarioPorIdAffinity_Exito_RetornaMapeoDesdeEntidad()
    {
        var idCompania = Guid.NewGuid();
        var usuario = new Usuario("u@b.com", "N", "A", TipoUsuario.Interno, idCompania);
        usuario.EstablecerIdAffinity(99);

        _mockObtenerUsuarioPorIdAffinity
            .Setup(x => x.EjecutarAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        var servicio = CrearServicio();
        var respuesta = await servicio.ObtenerUsuarioPorIdAffinity(
            new GrpcUsuarios.ObtenerUsuarioPorIdAffinitySolicitud { IdAffinity = 99 },
            CrearContexto());

        Assert.Equal(usuario.IdUsuario.ToString(), respuesta.IdUsuario);
        Assert.Equal(99, respuesta.IdAffinity);
    }

    [Fact]
    public async Task ObtenerIdAffinityPorCompania_IdCompaniaInvalido_RetornaRpcInternal()
    {
        var servicio = CrearServicio();
        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ObtenerIdAffinityPorCompania(
                new GrpcUsuarios.ObtenerIdAffinityPorCompaniaSolicitud { IdCompania = "invalido" },
                CrearContexto()));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
    }
}
