using Grpc.Core;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Api.PruebasUnitarias.Grpc;

/// <summary>
/// Pruebas unitarias para <see cref="MenuServicioGrpc"/>.
/// </summary>
public class MenuServicioGrpcPruebasUnitarias
{
    private readonly Mock<IObtenerComponentesServicio> _mockObtenerComponentesServicio;
    private readonly Mock<IPermisoServicio> _mockPermisoServicio;
    private readonly Mock<IComponenteUiPermisoServicio> _mockComponenteUiPermisoServicio;
    private readonly Mock<IObtenerParametrizacionVentanaServicio> _mockObtenerParametrizacionVentanaServicio;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly MenuServicioGrpc _servicioGrpc;

    public MenuServicioGrpcPruebasUnitarias()
    {
        _mockObtenerComponentesServicio = new Mock<IObtenerComponentesServicio>();
        _mockPermisoServicio = new Mock<IPermisoServicio>();
        _mockComponenteUiPermisoServicio = new Mock<IComponenteUiPermisoServicio>();
        _mockObtenerParametrizacionVentanaServicio = new Mock<IObtenerParametrizacionVentanaServicio>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();

        _servicioGrpc = new MenuServicioGrpc(
            _mockObtenerComponentesServicio.Object,
            _mockPermisoServicio.Object,
            _mockComponenteUiPermisoServicio.Object,
            _mockObtenerParametrizacionVentanaServicio.Object,
            _mockLoggerEventGrid.Object);
    }

    private static ServerCallContext CrearServerCallContext()
    {
        return new ServerCallContextPruebas(CancellationToken.None);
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
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MenuServicioGrpc(
                _mockObtenerComponentesServicio.Object,
                _mockPermisoServicio.Object,
                _mockComponenteUiPermisoServicio.Object,
                _mockObtenerParametrizacionVentanaServicio.Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerComponentes_Exitoso_DeberiaRetornarComponentes()
    {
        // Arrange
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var request = new ObtenerComponentesSolicitud();
        request.Ids.AddRange(ids.Select(id => id.ToString()));
        var context = CrearServerCallContext();

        var componentesEsperados = new List<ComponenteUIDto>
        {
            new ComponenteUIDto
            {
                Id = ids[0],
                Codigo = "COMP1",
                Nombre = "Componente 1",
                Icono = "icon1",
                Ruta = "/ruta1",
                Orden = 1,
                EsVisible = true,
                Activo = true
            },
            new ComponenteUIDto
            {
                Id = ids[1],
                Codigo = "COMP2",
                Nombre = "Componente 2",
                Icono = "icon2",
                Ruta = "/ruta2",
                Orden = 2,
                EsVisible = true,
                Activo = true
            }
        };

        _mockObtenerComponentesServicio
            .Setup(s => s.ObtenerComponentesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(componentesEsperados);

        // Act
        var resultado = await _servicioGrpc.ObtenerComponentes(request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Componentes.Count);
        Assert.Equal(ids[0].ToString(), resultado.Componentes[0].Id);
        Assert.Equal("COMP1", resultado.Componentes[0].Codigo);
        Assert.Equal("Componente 1", resultado.Componentes[0].Nombre);

        _mockObtenerComponentesServicio.Verify(
            s => s.ObtenerComponentesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerComponentes_ConExcepcion_DeberiaLanzarRpcException()
    {
        // Arrange
        var request = new ObtenerComponentesSolicitud();
        request.Ids.Add(Guid.NewGuid().ToString());
        var context = CrearServerCallContext();

        _mockObtenerComponentesServicio
            .Setup(s => s.ObtenerComponentesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error interno"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.ObtenerComponentes(request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("Error al obtener componentes", ex.Status.Detail);

        _mockLoggerEventGrid.Verify(
            l => l.Error(
                "Error al obtener componentes",
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerComponentePorCodigo_Exitoso_DeberiaRetornarComponente()
    {
        // Arrange
        var codigo = "COMP1";
        var request = new ObtenerComponentePorCodigoSolicitud { Codigo = codigo };
        var context = CrearServerCallContext();

        var componenteEsperado = new ComponenteUIDto
        {
            Id = Guid.NewGuid(),
            Codigo = codigo,
            Nombre = "Componente 1",
            Icono = "icon1",
            Ruta = "/ruta1",
            Orden = 1,
            EsVisible = true,
            Activo = true
        };

        _mockObtenerComponentesServicio
            .Setup(s => s.ObtenerPorCodigoAsync(codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(componenteEsperado);

        // Act
        var resultado = await _servicioGrpc.ObtenerComponentePorCodigo(request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Componente);
        Assert.Equal(codigo, resultado.Componente.Codigo);
        Assert.Equal("Componente 1", resultado.Componente.Nombre);

        _mockObtenerComponentesServicio.Verify(
            s => s.ObtenerPorCodigoAsync(codigo, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerComponentePorCodigo_NoEncontrado_DeberiaRetornarRespuestaVacia()
    {
        // Arrange
        var codigo = "COMP_NOEXISTE";
        var request = new ObtenerComponentePorCodigoSolicitud { Codigo = codigo };
        var context = CrearServerCallContext();

        _mockObtenerComponentesServicio
            .Setup(s => s.ObtenerPorCodigoAsync(codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ComponenteUIDto?)null);

        // Act
        var resultado = await _servicioGrpc.ObtenerComponentePorCodigo(request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.Null(resultado.Componente);
    }

    [Fact]
    public async Task ObtenerPermisosPorIds_Exitoso_DeberiaRetornarPermisos()
    {
        // Arrange
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var request = new ObtenerPermisosPorIdsSolicitud();
        request.Ids.AddRange(ids.Select(id => id.ToString()));
        var context = CrearServerCallContext();

        var permisosEsperados = new List<PermisoDto>
        {
            new PermisoDto
            {
                IdPermiso = ids[0],
                CodigoRecurso = "USUARIO",
                NombreRecurso = "Usuario",
                CodigoAccion = "LEER",
                NombreAccion = "Leer",
                Activo = true
            },
            new PermisoDto
            {
                IdPermiso = ids[1],
                CodigoRecurso = "USUARIO",
                NombreRecurso = "Usuario",
                CodigoAccion = "CREAR",
                NombreAccion = "Crear",
                Activo = true
            }
        };

        _mockPermisoServicio
            .Setup(s => s.ObtenerPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisosEsperados);

        // Act
        var resultado = await _servicioGrpc.ObtenerPermisosPorIds(request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Permisos.Count);
        Assert.Equal(ids[0].ToString(), resultado.Permisos[0].IdPermiso);
        Assert.Equal("USUARIO", resultado.Permisos[0].CodigoRecurso);

        _mockPermisoServicio.Verify(
            s => s.ObtenerPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPermisosPorComponente_Exitoso_DeberiaRetornarPermisos()
    {
        // Arrange
        var idComponenteUI = Guid.NewGuid();
        var request = new ObtenerPermisosPorComponenteSolicitud { IdComponente = idComponenteUI.ToString() };
        var context = CrearServerCallContext();

        var permisosEsperados = new List<ComponenteUiPermisoDto>
        {
            new ComponenteUiPermisoDto
            {
                IdComponenteUiPermiso = Guid.NewGuid(),
                IdComponenteUI = idComponenteUI,
                IdPermiso = Guid.NewGuid(),
                Permitido = true,
                Activo = true,
                Permiso = new PermisoDto
                {
                    IdPermiso = Guid.NewGuid(),
                    CodigoRecurso = "USUARIO",
                    NombreRecurso = "Usuario",
                    CodigoAccion = "LEER",
                    NombreAccion = "Leer",
                    Activo = true
                }
            }
        };

        _mockComponenteUiPermisoServicio
            .Setup(s => s.ObtenerPermisosPorComponenteAsync(idComponenteUI, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisosEsperados);

        // Act
        var resultado = await _servicioGrpc.ObtenerPermisosPorComponente(request, context);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado.Permisos);
        Assert.Equal(idComponenteUI.ToString(), resultado.Permisos[0].IdComponenteUi);
        Assert.True(resultado.Permisos[0].Permitido);

        _mockComponenteUiPermisoServicio.Verify(
            s => s.ObtenerPermisosPorComponenteAsync(idComponenteUI, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerParametrizacionVentana_Exitoso_DeberiaRetornarUrlJson()
    {
        var idComponenteUI = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        const string codigoConfig = "consultar-cliente-config";
        const string urlEsperada = "https://storage.blob.core.windows.net/container/config.json";

        var request = new ObtenerParametrizacionVentanaSolicitud
        {
            IdComponente = idComponenteUI.ToString(),
            IdCompania = idCompania.ToString(),
            CodigoConfiguracion = codigoConfig
        };
        var context = CrearServerCallContext();

        _mockObtenerParametrizacionVentanaServicio
            .Setup(s => s.ObtenerUrlJsonAsync(
                idComponenteUI,
                idCompania,
                codigoConfig,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(urlEsperada);

        var resultado = await _servicioGrpc.ObtenerParametrizacionVentana(request, context);

        Assert.NotNull(resultado);
        Assert.Equal(urlEsperada, resultado.UrlJson);

        _mockObtenerParametrizacionVentanaServicio.Verify(
            s => s.ObtenerUrlJsonAsync(
                idComponenteUI,
                idCompania,
                codigoConfig,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerParametrizacionVentana_ConExcepcion_DeberiaLanzarRpcException()
    {
        var request = new ObtenerParametrizacionVentanaSolicitud
        {
            IdComponente = Guid.NewGuid().ToString(),
            IdCompania = Guid.NewGuid().ToString(),
            CodigoConfiguracion = "codigo"
        };
        var context = CrearServerCallContext();

        _mockObtenerParametrizacionVentanaServicio
            .Setup(s => s.ObtenerUrlJsonAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de servicio"));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.ObtenerParametrizacionVentana(request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("parametrización de ventana", ex.Status.Detail);

        _mockLoggerEventGrid.Verify(
            l => l.Error("Error al obtener parametrización de ventana", It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerParametrizacionVentana_CuandoServicioDevuelveNull_DeberiaRetornarUrlJsonVacia()
    {
        var idComponenteUI = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var request = new ObtenerParametrizacionVentanaSolicitud
        {
            IdComponente = idComponenteUI.ToString(),
            IdCompania = idCompania.ToString(),
            CodigoConfiguracion = "inexistente"
        };
        var context = CrearServerCallContext();

        _mockObtenerParametrizacionVentanaServicio
            .Setup(s => s.ObtenerUrlJsonAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var resultado = await _servicioGrpc.ObtenerParametrizacionVentana(request, context);

        Assert.NotNull(resultado);
        Assert.Equal(string.Empty, resultado.UrlJson);
    }
}
