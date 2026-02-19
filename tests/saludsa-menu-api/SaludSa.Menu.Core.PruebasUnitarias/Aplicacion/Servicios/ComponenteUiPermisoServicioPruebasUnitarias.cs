using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Aplicacion.Servicios;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.PruebasUnitarias.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ComponenteUiPermisoServicio"/>.
/// </summary>
public class ComponenteUiPermisoServicioPruebasUnitarias
{
    private readonly Mock<IComponenteUiPermisoRepositorio> _mockRelacionRepositorio;
    private readonly Mock<IComponenteUIRepositorio> _mockComponenteRepositorio;
    private readonly Mock<IPermisoRepositorio> _mockPermisoRepositorio;
    private readonly ComponenteUiPermisoServicio _servicio;

    /// <summary>
    /// Inicializa una nueva instancia de la clase de pruebas.
    /// </summary>
    public ComponenteUiPermisoServicioPruebasUnitarias()
    {
        _mockRelacionRepositorio = new Mock<IComponenteUiPermisoRepositorio>();
        _mockComponenteRepositorio = new Mock<IComponenteUIRepositorio>();
        _mockPermisoRepositorio = new Mock<IPermisoRepositorio>();
        _servicio = new ComponenteUiPermisoServicio(
            _mockRelacionRepositorio.Object,
            _mockComponenteRepositorio.Object,
            _mockPermisoRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioRelacionNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ComponenteUiPermisoServicio(null!, _mockComponenteRepositorio.Object, _mockPermisoRepositorio.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConComponenteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ComponenteUiPermisoServicio(_mockRelacionRepositorio.Object, null!, _mockPermisoRepositorio.Object));
        Assert.Equal("componenteUIRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConPermisoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ComponenteUiPermisoServicio(_mockRelacionRepositorio.Object, _mockComponenteRepositorio.Object, null!));
        Assert.Equal("permisoRepositorio", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerPermisosPorComponenteAsync_CuandoComponenteNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        _mockComponenteRepositorio
            .Setup(r => r.ObtenerPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ComponenteUI>());

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _servicio.ObtenerPermisosPorComponenteAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task ObtenerPermisosPorComponenteAsync_Exitoso_DeberiaRetornarDtos()
    {
        var componente = CrearComponente("MENU_DASHBOARD", "Dashboard", null);
        var permiso = CrearPermiso("MENU", "VER", "tester");
        var relacion = new ComponenteUiPermiso(componente.IdComponenteUI, permiso.IdPermiso, true, "tester");

        _mockComponenteRepositorio
            .Setup(r => r.ObtenerPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { componente });

        _mockRelacionRepositorio
            .Setup(r => r.ObtenerPorComponenteUIAsync(componente.IdComponenteUI, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { relacion });

        var resultado = (await _servicio.ObtenerPermisosPorComponenteAsync(componente.IdComponenteUI, CancellationToken.None)).ToList();

        Assert.Single(resultado);
        Assert.Equal(relacion.IdComponenteUiPermiso, resultado[0].IdComponenteUiPermiso);
        Assert.Equal(relacion.IdPermiso, resultado[0].IdPermiso);
    }

    [Fact]
    public async Task AsignarPermisoAsync_CuandoPermisoNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        var componente = CrearComponente("MENU_REPORTES", "Reportes", null);
        var dto = new AsignarPermisoAComponenteDto
        {
            IdPermiso = Guid.NewGuid(),
            Permitido = true
        };

        _mockComponenteRepositorio
            .Setup(r => r.ObtenerPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { componente });

        _mockPermisoRepositorio
            .Setup(r => r.ObtenerPorIdAsync(dto.IdPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Permiso?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _servicio.AsignarPermisoAsync(componente.IdComponenteUI, dto, "tester", CancellationToken.None));
    }

    [Fact]
    public async Task AsignarPermisoAsync_CuandoRelacionInactiva_DeberiaReactivarYActualizar()
    {
        var componente = CrearComponente("MENU_CONFIG", "Configuracion", null);
        var permiso = CrearPermiso("MENU", "EDITAR", "tester");
        var dto = new AsignarPermisoAComponenteDto { IdPermiso = permiso.IdPermiso, Permitido = true };
        var relacionExistente = new ComponenteUiPermiso(componente.IdComponenteUI, permiso.IdPermiso, false, "tester");
        relacionExistente.Eliminar("tester");

        _mockComponenteRepositorio
            .Setup(r => r.ObtenerPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { componente });

        _mockPermisoRepositorio
            .Setup(r => r.ObtenerPorIdAsync(permiso.IdPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permiso);

        _mockRelacionRepositorio
            .Setup(r => r.ObtenerPorComponenteYPermisoAsync(componente.IdComponenteUI, permiso.IdPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync(relacionExistente);

        _mockRelacionRepositorio
            .Setup(r => r.ActualizarAsync(relacionExistente, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var resultado = await _servicio.AsignarPermisoAsync(componente.IdComponenteUI, dto, "auditor", CancellationToken.None);

        Assert.True(resultado.Activo);
        Assert.True(resultado.Permitido);
        _mockRelacionRepositorio.Verify(r => r.ActualizarAsync(relacionExistente, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AsignarPermisoAsync_CuandoNoExisteRelacion_DeberiaCrearNueva()
    {
        var componente = CrearComponente("BOTON_EXPORTAR", "Exportar", null);
        var permiso = CrearPermiso("REPORTE", "DESCARGAR", "tester");
        var dto = new AsignarPermisoAComponenteDto { IdPermiso = permiso.IdPermiso, Permitido = true };

        _mockComponenteRepositorio
            .Setup(r => r.ObtenerPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { componente });

        _mockPermisoRepositorio
            .Setup(r => r.ObtenerPorIdAsync(permiso.IdPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permiso);

        _mockRelacionRepositorio
            .Setup(r => r.ObtenerPorComponenteYPermisoAsync(componente.IdComponenteUI, permiso.IdPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ComponenteUiPermiso?)null);

        _mockRelacionRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<ComponenteUiPermiso>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ComponenteUiPermiso relacion, CancellationToken _) => relacion);

        var resultado = await _servicio.AsignarPermisoAsync(componente.IdComponenteUI, dto, "auditor", CancellationToken.None);

        Assert.Equal(componente.IdComponenteUI, resultado.IdComponenteUI);
        Assert.Equal(permiso.IdPermiso, resultado.IdPermiso);
        _mockRelacionRepositorio.Verify(r => r.CrearAsync(It.IsAny<ComponenteUiPermiso>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DesasignarPermisoAsync_CuandoNoExisteRelacion_DeberiaLanzarEntidadNoEncontradaException()
    {
        _mockRelacionRepositorio
            .Setup(r => r.ObtenerPorComponenteYPermisoAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ComponenteUiPermiso?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _servicio.DesasignarPermisoAsync(Guid.NewGuid(), Guid.NewGuid(), "tester", CancellationToken.None));
    }

    [Fact]
    public async Task DesasignarPermisoAsync_Exitoso_DeberiaMarcarInactivoYActualizar()
    {
        var componente = CrearComponente("MENU_ADMIN", "Administracion", null);
        var permiso = CrearPermiso("ADMIN", "VER", "tester");
        var relacion = new ComponenteUiPermiso(componente.IdComponenteUI, permiso.IdPermiso, true, "tester");

        _mockRelacionRepositorio
            .Setup(r => r.ObtenerPorComponenteYPermisoAsync(componente.IdComponenteUI, permiso.IdPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync(relacion);

        _mockRelacionRepositorio
            .Setup(r => r.ActualizarAsync(relacion, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _servicio.DesasignarPermisoAsync(componente.IdComponenteUI, permiso.IdPermiso, "auditor", CancellationToken.None);

        Assert.False(relacion.Activo);
        _mockRelacionRepositorio.Verify(r => r.ActualizarAsync(relacion, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ActualizarPermisoAsync_CuandoNoExisteRelacion_DeberiaLanzarEntidadNoEncontradaException()
    {
        _mockRelacionRepositorio
            .Setup(r => r.ObtenerPorComponenteYPermisoAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ComponenteUiPermiso?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _servicio.ActualizarPermisoAsync(Guid.NewGuid(), Guid.NewGuid(), true, "tester", CancellationToken.None));
    }

    [Fact]
    public async Task ActualizarPermisoAsync_Exitoso_DeberiaActualizarYRetornarDto()
    {
        var componente = CrearComponente("MENU_FACTURAS", "Facturas", null);
        var permiso = CrearPermiso("FACTURA", "EDITAR", "tester");
        var relacion = new ComponenteUiPermiso(componente.IdComponenteUI, permiso.IdPermiso, false, "tester");

        _mockRelacionRepositorio
            .Setup(r => r.ObtenerPorComponenteYPermisoAsync(componente.IdComponenteUI, permiso.IdPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync(relacion);

        _mockRelacionRepositorio
            .Setup(r => r.ActualizarAsync(relacion, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockPermisoRepositorio
            .Setup(r => r.ObtenerPorIdAsync(permiso.IdPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permiso);

        var resultado = await _servicio.ActualizarPermisoAsync(
            componente.IdComponenteUI,
            permiso.IdPermiso,
            true,
            "auditor",
            CancellationToken.None);

        Assert.True(resultado.Permitido);
        Assert.NotNull(resultado.Permiso);
        Assert.Equal(permiso.CodigoRecurso, resultado.Permiso!.CodigoRecurso);
    }

    private static ComponenteUI CrearComponente(string codigo, string nombre, Guid? idPadre)
    {
        return new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: codigo,
            NombreComponente: nombre,
            Ruta: "/api/menu",
            Icono: "home",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: idPadre,
            UsuarioAuditoria: "tester"));
    }

    private static Permiso CrearPermiso(string codigoRecurso, string codigoAccion, string usuarioAuditoria)
    {
        return new Permiso(
            codigoRecurso,
            $"{codigoRecurso} Nombre",
            codigoAccion,
            $"{codigoAccion} Nombre",
            "/api/recurso",
            "descripcion",
            false,
            usuarioAuditoria);
    }
}
