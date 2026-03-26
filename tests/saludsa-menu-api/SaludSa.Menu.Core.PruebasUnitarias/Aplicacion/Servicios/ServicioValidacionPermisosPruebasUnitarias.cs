using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Core.Aplicacion.Servicios;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.PruebasUnitarias.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioValidacionPermisos"/>.
/// </summary>
public class ServicioValidacionPermisosPruebasUnitarias
{
    private readonly Mock<IRepositorioValidacionPermisos> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ServicioValidacionPermisos _servicio;

    /// <summary>
    /// Inicializa una nueva instancia de la clase de pruebas.
    /// </summary>
    public ServicioValidacionPermisosPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IRepositorioValidacionPermisos>();
        _mockLogger = new Mock<ILoggerPort>();
        _servicio = new ServicioValidacionPermisos(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ServicioValidacionPermisos(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ServicioValidacionPermisos(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task ValidarPermisoAsync_CuandoNoHayPermiso_DeberiaRetornarDenegado()
    {
        var idUsuario = Guid.NewGuid();
        const string ruta = "/api/menu/v1/menu";

        _mockRepositorio
            .Setup(r => r.ObtenerPermisoPorRutaAsync(idUsuario, ruta, "GET", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Permiso?)null);

        var resultado = await _servicio.ValidarPermisoAsync(idUsuario, ruta, "GET", CancellationToken.None);

        Assert.False(resultado.Permitido);
        Assert.NotNull(resultado.Mensaje);
        Assert.Contains(ruta, resultado.Mensaje!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ValidarPermisoAsync_ConSoloAutenticacion_DeberiaRetornarPermitidoConMensajeEsperado()
    {
        var idUsuario = Guid.NewGuid();
        var permiso = CrearPermiso("MENU", "VER", true);

        _mockRepositorio
            .Setup(r => r.ObtenerPermisoPorRutaAsync(idUsuario, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(permiso);

        var resultado = await _servicio.ValidarPermisoAsync(idUsuario, "/api/menu/v1/menu", "GET", CancellationToken.None);

        Assert.True(resultado.Permitido);
        Assert.NotNull(resultado.Permiso);
        Assert.Equal("Acceso permitido (solo requiere autenticación)", resultado.Mensaje);
        Assert.True(resultado.Permiso!.SoloRequiereAutenticacion);
    }

    [Fact]
    public async Task ValidarPermisoAsync_ConPermisoAsignado_DeberiaRetornarPermitido()
    {
        var idUsuario = Guid.NewGuid();
        var permiso = CrearPermiso("MENU", "EDITAR", false);

        _mockRepositorio
            .Setup(r => r.ObtenerPermisoPorRutaAsync(idUsuario, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(permiso);

        var resultado = await _servicio.ValidarPermisoAsync(idUsuario, "/api/menu/v1/editar", "PUT", CancellationToken.None);

        Assert.True(resultado.Permitido);
        Assert.Equal("Permiso validado correctamente", resultado.Mensaje);
        Assert.NotNull(resultado.Permiso);
        Assert.Equal("EDITAR", resultado.Permiso!.CodigoAccion);
    }

    [Fact]
    public async Task ValidarPermisoAsync_CuandoRepositorioFalla_DeberiaRegistrarErrorYRetornarDenegado()
    {
        var idUsuario = Guid.NewGuid();
        const string ruta = "/api/menu/v1/fallo";

        _mockRepositorio
            .Setup(r => r.ObtenerPermisoPorRutaAsync(idUsuario, ruta, "GET", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo de prueba"));

        var resultado = await _servicio.ValidarPermisoAsync(idUsuario, ruta, "GET", CancellationToken.None);

        Assert.False(resultado.Permitido);
        Assert.Equal("Error al validar permiso", resultado.Mensaje);
        _mockLogger.Verify(
            l => l.Error(It.Is<string>(m => m.Contains("Error al validar permiso", StringComparison.Ordinal)), It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPermisosUsuarioAsync_Exitoso_DeberiaRetornarPermisosMapeados()
    {
        var idUsuario = Guid.NewGuid();
        var permisos = new[]
        {
            CrearPermiso("REPORTE", "VER", false),
            CrearPermiso("REPORTE", "DESCARGAR", false)
        };

        _mockRepositorio
            .Setup(r => r.ObtenerPermisosUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisos);

        var resultado = (await _servicio.ObtenerPermisosUsuarioAsync(idUsuario, CancellationToken.None)).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Equal("REPORTE", resultado[0].CodigoRecurso);
        Assert.Equal("VER", resultado[0].CodigoAccion);
    }

    [Fact]
    public async Task ObtenerPermisosUsuarioAsync_CuandoRepositorioFalla_DeberiaRegistrarErrorYRetornarVacio()
    {
        var idUsuario = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ObtenerPermisosUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("fallo"));

        var resultado = (await _servicio.ObtenerPermisosUsuarioAsync(idUsuario, CancellationToken.None)).ToList();

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(It.Is<string>(m => m.Contains("Error al obtener permisos", StringComparison.Ordinal)), It.IsAny<Exception>()),
            Times.Once);
    }

    private static Permiso CrearPermiso(string codigoRecurso, string codigoAccion, bool soloRequiereAutenticacion)
    {
        return new Permiso(
            codigoRecurso,
            $"{codigoRecurso} Nombre",
            codigoAccion,
            $"{codigoAccion} Nombre",
            "/api/recurso",
            "descripcion",
            soloRequiereAutenticacion,
            "tester");
    }
}
