using Grpc.Core;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.DTOs;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Api.Grpc;

namespace SaludSa.Menu.Api.PruebasUnitarias.Grpc;

/// <summary>
/// Pruebas unitarias para <see cref="PermisosServicioGrpc"/>.
/// </summary>
public class PermisosServicioGrpcPruebasUnitarias
{
    private readonly Mock<IServicioValidacionPermisos> _mockServicioValidacionPermisos;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly PermisosServicioGrpc _servicioGrpc;

    public PermisosServicioGrpcPruebasUnitarias()
    {
        _mockServicioValidacionPermisos = new Mock<IServicioValidacionPermisos>();
        _mockLogger = new Mock<ILoggerPort>();

        _servicioGrpc = new PermisosServicioGrpc(
            _mockServicioValidacionPermisos.Object,
            _mockLogger.Object);
    }

    private static ServerCallContext CrearServerCallContext()
    {
        return new ServerCallContextPruebas(CancellationToken.None);
    }

    private static object CrearSolicitudGrpc(string nombreCompletoTipo, Dictionary<string, object> propiedades)
    {
        var tipoSolicitud = Type.GetType(nombreCompletoTipo);
        if (tipoSolicitud == null)
        {
            tipoSolicitud = typeof(PermisosServicioGrpc).Assembly.GetType(nombreCompletoTipo);
        }
        if (tipoSolicitud == null)
        {
            var assemblyCompartido = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "SaludSa.Compartido");
            if (assemblyCompartido != null)
            {
                tipoSolicitud = assemblyCompartido.GetType(nombreCompletoTipo);
            }
        }
        Assert.NotNull(tipoSolicitud);

        var solicitud = Activator.CreateInstance(tipoSolicitud);
        Assert.NotNull(solicitud);

        foreach (var propiedad in propiedades)
        {
            var prop = tipoSolicitud.GetProperty(propiedad.Key);
            if (prop != null)
            {
                prop.SetValue(solicitud, propiedad.Value);
            }
        }

        return solicitud;
    }

    /// <summary>
    /// Contexto mínimo de gRPC para pruebas unitarias.
    /// </summary>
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

        protected override string MethodCore => "test_method";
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

    [Fact]
    public void Constructor_ConServicioValidacionPermisosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PermisosServicioGrpc(
                null!,
                _mockLogger.Object));

        Assert.Equal("servicioValidacionPermisos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PermisosServicioGrpc(
                _mockServicioValidacionPermisos.Object,
                null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task ValidarPermiso_ConIdUsuarioInvalido_DeberiaRetornarPermitidoFalse()
    {
        // Arrange
        var request = CrearSolicitudGrpc(
            "SaludSa.Compartido.Grpc.Permisos.ValidarPermisoRequest",
            new Dictionary<string, object>
            {
                { "IdUsuario", "no-es-un-guid" },
                { "RutaApi", "/api/test" }
            });
        var context = CrearServerCallContext();

        // Act
        dynamic resultado = await _servicioGrpc.ValidarPermiso((dynamic)request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.Permitido);
        Assert.Contains("inválido", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidarPermiso_ConRutaApiVacia_DeberiaRetornarPermitidoFalse()
    {
        // Arrange
        var request = CrearSolicitudGrpc(
            "SaludSa.Compartido.Grpc.Permisos.ValidarPermisoRequest",
            new Dictionary<string, object>
            {
                { "IdUsuario", Guid.NewGuid().ToString() },
                { "RutaApi", "" }
            });
        var context = CrearServerCallContext();

        // Act
        dynamic resultado = await _servicioGrpc.ValidarPermiso((dynamic)request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.Permitido);
        Assert.Contains("requerida", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidarPermiso_Exitoso_DeberiaRetornarPermitidoTrue()
    {
        // Arrange
        var idUsuario = Guid.NewGuid();
        var rutaApi = "/api/test";
        var metodoHttp = "GET";
        var request = CrearSolicitudGrpc(
            "SaludSa.Compartido.Grpc.Permisos.ValidarPermisoRequest",
            new Dictionary<string, object>
            {
                { "IdUsuario", idUsuario.ToString() },
                { "RutaApi", rutaApi },
                { "MetodoHttp", metodoHttp }
            });
        var context = CrearServerCallContext();

        var resultadoValidacion = new ResultadoValidacionPermiso
        {
            Permitido = true,
            Mensaje = "Permiso válido",
            Permiso = new PermisoDto
            {
                IdPermiso = Guid.NewGuid(),
                CodigoRecurso = "USUARIO",
                NombreRecurso = "Usuario",
                CodigoAccion = "LEER",
                NombreAccion = "Leer",
                Activo = true
            }
        };

        _mockServicioValidacionPermisos
            .Setup(s => s.ValidarPermisoAsync(
                idUsuario,
                rutaApi,
                metodoHttp,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoValidacion);

        // Act
        dynamic resultado = await _servicioGrpc.ValidarPermiso((dynamic)request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.Permitido);
        Assert.Equal("Permiso válido", resultado.Mensaje);
        Assert.NotNull(resultado.Permiso);

        _mockServicioValidacionPermisos.Verify(
            s => s.ValidarPermisoAsync(
                idUsuario,
                rutaApi,
                metodoHttp,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ValidarPermiso_ConExcepcion_DeberiaRetornarPermitidoFalse()
    {
        // Arrange
        var idUsuario = Guid.NewGuid();
        var rutaApi = "/api/test";
        var request = CrearSolicitudGrpc(
            "SaludSa.Compartido.Grpc.Permisos.ValidarPermisoRequest",
            new Dictionary<string, object>
            {
                { "IdUsuario", idUsuario.ToString() },
                { "RutaApi", rutaApi }
            });
        var context = CrearServerCallContext();

        _mockServicioValidacionPermisos
            .Setup(s => s.ValidarPermisoAsync(
                idUsuario,
                rutaApi,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error interno"));

        // Act
        dynamic resultado = await _servicioGrpc.ValidarPermiso((dynamic)request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.Permitido);
        Assert.Contains("Error al validar permiso", resultado.Mensaje);

        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al validar permiso")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPermisosUsuario_ConIdUsuarioInvalido_DeberiaRetornarRespuestaVacia()
    {
        // Arrange
        var request = CrearSolicitudGrpc(
            "SaludSa.Compartido.Grpc.Permisos.ObtenerPermisosUsuarioRequest",
            new Dictionary<string, object>
            {
                { "IdUsuario", "no-es-un-guid" }
            });
        var context = CrearServerCallContext();

        // Act
        dynamic resultado = await _servicioGrpc.ObtenerPermisosUsuario((dynamic)request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado.Permisos);
    }

    [Fact]
    public async Task ObtenerPermisosUsuario_Exitoso_DeberiaRetornarPermisos()
    {
        // Arrange
        var idUsuario = Guid.NewGuid();
        var request = CrearSolicitudGrpc(
            "SaludSa.Compartido.Grpc.Permisos.ObtenerPermisosUsuarioRequest",
            new Dictionary<string, object>
            {
                { "IdUsuario", idUsuario.ToString() }
            });
        var context = CrearServerCallContext();

        var permisosEsperados = new List<PermisoDto>
        {
            new PermisoDto
            {
                IdPermiso = Guid.NewGuid(),
                CodigoRecurso = "USUARIO",
                NombreRecurso = "Usuario",
                CodigoAccion = "LEER",
                NombreAccion = "Leer",
                Activo = true
            }
        };

        _mockServicioValidacionPermisos
            .Setup(s => s.ObtenerPermisosUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisosEsperados);

        // Act
        dynamic resultado = await _servicioGrpc.ObtenerPermisosUsuario((dynamic)request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado.Permisos);
        Assert.Equal(permisosEsperados[0].IdPermiso.ToString(), resultado.Permisos[0].IdPermiso);
        Assert.Equal("USUARIO", resultado.Permisos[0].CodigoRecurso);

        _mockServicioValidacionPermisos.Verify(
            s => s.ObtenerPermisosUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPermisosUsuario_ConExcepcion_DeberiaRetornarRespuestaVacia()
    {
        // Arrange
        var idUsuario = Guid.NewGuid();
        var request = CrearSolicitudGrpc(
            "SaludSa.Compartido.Grpc.Permisos.ObtenerPermisosUsuarioRequest",
            new Dictionary<string, object>
            {
                { "IdUsuario", idUsuario.ToString() }
            });
        var context = CrearServerCallContext();

        _mockServicioValidacionPermisos
            .Setup(s => s.ObtenerPermisosUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error interno"));

        // Act
        dynamic resultado = await _servicioGrpc.ObtenerPermisosUsuario((dynamic)request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado.Permisos);

        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al obtener permisos del usuario")),
                It.IsAny<Exception>()),
            Times.Once);
    }
}
