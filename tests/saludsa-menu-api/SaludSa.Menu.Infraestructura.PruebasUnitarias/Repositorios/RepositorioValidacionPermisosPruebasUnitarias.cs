using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Salida;
using SaludSa.Menu.Infraestructura.Persistencia;
using SaludSa.Menu.Infraestructura.Repositorios;

namespace SaludSa.Menu.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="RepositorioValidacionPermisos"/>.
/// </summary>
public class RepositorioValidacionPermisosPruebasUnitarias
{
    private MenuContextoDb CrearContexto()
    {
        var options = new DbContextOptionsBuilder<MenuContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new MenuContextoDb(options);
    }

    [Fact]
    public void Constructor_ConContextoNull_DeberiaLanzarArgumentNullException()
    {
        var mockClientePerfilGrpc = new Mock<IClientePerfilGrpc>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockNormalizacionRutas = new Mock<IServicioNormalizacionRutas>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RepositorioValidacionPermisos(
                null!,
                mockClientePerfilGrpc.Object,
                mockLogger.Object,
                mockNormalizacionRutas.Object));

        Assert.Equal("contexto", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConClientePerfilGrpcNull_DeberiaLanzarArgumentNullException()
    {
        using var contexto = CrearContexto();
        var mockLogger = new Mock<ILoggerPort>();
        var mockNormalizacionRutas = new Mock<IServicioNormalizacionRutas>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RepositorioValidacionPermisos(
                contexto,
                null!,
                mockLogger.Object,
                mockNormalizacionRutas.Object));

        Assert.Equal("clientePerfilGrpc", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        using var contexto = CrearContexto();
        var mockClientePerfilGrpc = new Mock<IClientePerfilGrpc>();
        var mockNormalizacionRutas = new Mock<IServicioNormalizacionRutas>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RepositorioValidacionPermisos(
                contexto,
                mockClientePerfilGrpc.Object,
                null!,
                mockNormalizacionRutas.Object));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConNormalizacionRutasNull_DeberiaLanzarArgumentNullException()
    {
        using var contexto = CrearContexto();
        var mockClientePerfilGrpc = new Mock<IClientePerfilGrpc>();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RepositorioValidacionPermisos(
                contexto,
                mockClientePerfilGrpc.Object,
                mockLogger.Object,
                null!));

        Assert.Equal("normalizacionRutas", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerPermisoPorRutaAsync_ConPermisoSoloAutenticacion_DeberiaRetornarPermiso()
    {
        // Arrange
        using var contexto = CrearContexto();
        var mockClientePerfilGrpc = new Mock<IClientePerfilGrpc>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockNormalizacionRutas = new Mock<IServicioNormalizacionRutas>();

        var rutaApi = "/api/test";
        var rutaNormalizada = "/api/test";
        mockNormalizacionRutas
            .Setup(s => s.NormalizarRuta(rutaApi, It.IsAny<string>()))
            .Returns(rutaNormalizada);

        var permiso = new Permiso(
            codigoRecurso: "TEST",
            nombreRecurso: "Test",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: rutaApi,
            descripcionPermiso: null,
            soloRequiereAutenticacion: true,
            usuarioAuditoria: "test");

        contexto.Permisos.Add(permiso);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioValidacionPermisos(
            contexto,
            mockClientePerfilGrpc.Object,
            mockLogger.Object,
            mockNormalizacionRutas.Object);

        // Act
        var resultado = await repositorio.ObtenerPermisoPorRutaAsync(
            Guid.NewGuid(),
            rutaApi,
            "GET",
            CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(permiso.IdPermiso, resultado.IdPermiso);
        Assert.True(resultado.SoloRequiereAutenticacion);
    }

    [Fact]
    public async Task ObtenerPermisoPorRutaAsync_ConPermisoAsignadoAlUsuario_DeberiaRetornarPermiso()
    {
        // Arrange
        using var contexto = CrearContexto();
        var idUsuario = Guid.NewGuid();
        var mockClientePerfilGrpc = new Mock<IClientePerfilGrpc>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockNormalizacionRutas = new Mock<IServicioNormalizacionRutas>();

        var componente = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente 1",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        var rutaApi = "/api/test";
        var rutaNormalizada = "/api/test";
        mockNormalizacionRutas
            .Setup(s => s.NormalizarRuta(rutaApi, It.IsAny<string>()))
            .Returns(rutaNormalizada);

        var permiso = new Permiso(
            codigoRecurso: "TEST",
            nombreRecurso: "Test",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: rutaApi,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        var relacion = new ComponenteUiPermiso(
            idComponenteUI: componente.IdComponenteUI,
            idPermiso: permiso.IdPermiso,
            permitido: true,
            usuarioAuditoria: "test");

        contexto.ComponentesUI.Add(componente);
        contexto.Permisos.Add(permiso);
        contexto.ComponenteUiPermisos.Add(relacion);
        await contexto.SaveChangesAsync();

        mockClientePerfilGrpc
            .Setup(c => c.ObtenerComponentesUIUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { componente.IdComponenteUI });

        var repositorio = new RepositorioValidacionPermisos(
            contexto,
            mockClientePerfilGrpc.Object,
            mockLogger.Object,
            mockNormalizacionRutas.Object);

        // Act
        var resultado = await repositorio.ObtenerPermisoPorRutaAsync(
            idUsuario,
            rutaApi,
            "GET",
            CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(permiso.IdPermiso, resultado.IdPermiso);
    }

    [Fact]
    public async Task ObtenerPermisoPorRutaAsync_ConUsuarioSinComponentes_DeberiaRetornarNull()
    {
        // Arrange
        using var contexto = CrearContexto();
        var idUsuario = Guid.NewGuid();
        var mockClientePerfilGrpc = new Mock<IClientePerfilGrpc>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockNormalizacionRutas = new Mock<IServicioNormalizacionRutas>();

        var rutaApi = "/api/test";
        var rutaNormalizada = "/api/test";
        mockNormalizacionRutas
            .Setup(s => s.NormalizarRuta(rutaApi, It.IsAny<string>()))
            .Returns(rutaNormalizada);

        mockClientePerfilGrpc
            .Setup(c => c.ObtenerComponentesUIUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Empty<Guid>());

        var repositorio = new RepositorioValidacionPermisos(
            contexto,
            mockClientePerfilGrpc.Object,
            mockLogger.Object,
            mockNormalizacionRutas.Object);

        // Act
        var resultado = await repositorio.ObtenerPermisoPorRutaAsync(
            idUsuario,
            rutaApi,
            "GET",
            CancellationToken.None);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPermisosUsuarioAsync_ConUsuarioConPermisos_DeberiaRetornarPermisos()
    {
        // Arrange
        using var contexto = CrearContexto();
        var idUsuario = Guid.NewGuid();
        var mockClientePerfilGrpc = new Mock<IClientePerfilGrpc>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockNormalizacionRutas = new Mock<IServicioNormalizacionRutas>();

        var componente = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente 1",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        var permiso = new Permiso(
            codigoRecurso: "TEST",
            nombreRecurso: "Test",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        var relacion = new ComponenteUiPermiso(
            idComponenteUI: componente.IdComponenteUI,
            idPermiso: permiso.IdPermiso,
            permitido: true,
            usuarioAuditoria: "test");

        contexto.ComponentesUI.Add(componente);
        contexto.Permisos.Add(permiso);
        contexto.ComponenteUiPermisos.Add(relacion);
        await contexto.SaveChangesAsync();

        mockClientePerfilGrpc
            .Setup(c => c.ObtenerComponentesUIUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { componente.IdComponenteUI });

        var repositorio = new RepositorioValidacionPermisos(
            contexto,
            mockClientePerfilGrpc.Object,
            mockLogger.Object,
            mockNormalizacionRutas.Object);

        // Act
        var resultado = await repositorio.ObtenerPermisosUsuarioAsync(idUsuario, CancellationToken.None);

        // Assert
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(permiso.IdPermiso, lista[0].IdPermiso);
    }

    [Fact]
    public async Task ObtenerPermisosUsuarioAsync_ConExcepcion_DeberiaRetornarListaVacia()
    {
        // Arrange
        using var contexto = CrearContexto();
        var idUsuario = Guid.NewGuid();
        var mockClientePerfilGrpc = new Mock<IClientePerfilGrpc>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockNormalizacionRutas = new Mock<IServicioNormalizacionRutas>();

        mockClientePerfilGrpc
            .Setup(c => c.ObtenerComponentesUIUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error en gRPC"));

        var repositorio = new RepositorioValidacionPermisos(
            contexto,
            mockClientePerfilGrpc.Object,
            mockLogger.Object,
            mockNormalizacionRutas.Object);

        // Act
        var resultado = await repositorio.ObtenerPermisosUsuarioAsync(idUsuario, CancellationToken.None);

        // Assert
        Assert.Empty(resultado);

        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al obtener permisos del usuario")),
                It.IsAny<Exception>()),
            Times.Once);
    }
}
