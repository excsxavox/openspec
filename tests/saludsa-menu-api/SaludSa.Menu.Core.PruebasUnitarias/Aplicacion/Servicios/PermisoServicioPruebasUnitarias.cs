using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Aplicacion.Servicios;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.PruebasUnitarias.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="PermisoServicio"/>.
/// </summary>
public class PermisoServicioPruebasUnitarias
{
    private readonly Mock<IPermisoRepositorio> _mockRepositorio;
    private readonly PermisoServicio _servicio;

    /// <summary>
    /// Inicializa una nueva instancia de la clase de pruebas.
    /// </summary>
    public PermisoServicioPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IPermisoRepositorio>();
        _servicio = new PermisoServicio(_mockRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new PermisoServicio(null!));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerTodosAsync_ConDatos_DeberiaMapearCorrectamente()
    {
        var permisos = new List<Permiso>
        {
            CrearPermiso("USUARIO", "LEER", "tester"),
            CrearPermiso("USUARIO", "CREAR", "tester")
        };

        _mockRepositorio
            .Setup(r => r.ObtenerTodosActivosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisos);

        var resultado = (await _servicio.ObtenerTodosAsync(CancellationToken.None)).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Equal("USUARIO", resultado[0].CodigoRecurso);
        Assert.Equal("LEER", resultado[0].CodigoAccion);
        _mockRepositorio.Verify(r => r.ObtenerTodosActivosAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Permiso?)null);

        var resultado = await _servicio.ObtenerPorIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task CrearAsync_CuandoYaExiste_DeberiaLanzarEntidadYaExisteException()
    {
        var dto = new CrearPermisoDto
        {
            CodigoRecurso = "USUARIO",
            NombreRecurso = "Usuario",
            CodigoAccion = "LEER",
            NombreAccion = "Leer"
        };

        _mockRepositorio
            .Setup(r => r.ExistePorCodigoRecursoYAccionAsync(
                dto.CodigoRecurso,
                dto.CodigoAccion,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<EntidadYaExisteException>(() =>
            _servicio.CrearAsync(dto, "tester", CancellationToken.None));

        _mockRepositorio.Verify(r => r.CrearAsync(It.IsAny<Permiso>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CrearAsync_Exitoso_DeberiaCrearYRetornarDto()
    {
        var dto = new CrearPermisoDto
        {
            CodigoRecurso = "REPORTE",
            NombreRecurso = "Reporte",
            CodigoAccion = "DESCARGAR",
            NombreAccion = "Descargar",
            API = "/api/reportes/v1/descargar",
            DescripcionPermiso = "Permite descargar reportes",
            SoloRequiereAutenticacion = true
        };

        _mockRepositorio
            .Setup(r => r.ExistePorCodigoRecursoYAccionAsync(
                dto.CodigoRecurso,
                dto.CodigoAccion,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _mockRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Permiso>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Permiso p, CancellationToken _) => p);

        var resultado = await _servicio.CrearAsync(dto, "tester", CancellationToken.None);

        Assert.Equal(dto.CodigoRecurso, resultado.CodigoRecurso);
        Assert.Equal(dto.CodigoAccion, resultado.CodigoAccion);
        Assert.True(resultado.SoloRequiereAutenticacion);
        _mockRepositorio.Verify(r => r.CrearAsync(It.IsAny<Permiso>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ActualizarAsync_CuandoNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Permiso?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _servicio.ActualizarAsync(Guid.NewGuid(), new ActualizarPermisoDto(), "tester", CancellationToken.None));
    }

    [Fact]
    public async Task ActualizarAsync_Exitoso_DeberiaActualizarYRetornarDto()
    {
        var permiso = CrearPermiso("USUARIO", "EDITAR", "tester");
        var idPermiso = permiso.IdPermiso;
        var dto = new ActualizarPermisoDto
        {
            NombreRecurso = "Usuario Actualizado",
            NombreAccion = "Editar Actualizado",
            API = "/api/usuarios/v2/editar",
            DescripcionPermiso = "Descripcion actualizada",
            SoloRequiereAutenticacion = true
        };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permiso);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(permiso, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var resultado = await _servicio.ActualizarAsync(idPermiso, dto, "auditor", CancellationToken.None);

        Assert.Equal(idPermiso, resultado.IdPermiso);
        Assert.Equal(dto.NombreRecurso, resultado.NombreRecurso);
        Assert.Equal(dto.NombreAccion, resultado.NombreAccion);
        Assert.True(resultado.SoloRequiereAutenticacion);
        _mockRepositorio.Verify(r => r.ActualizarAsync(permiso, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EliminarAsync_CuandoNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Permiso?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _servicio.EliminarAsync(Guid.NewGuid(), "tester", CancellationToken.None));
    }

    [Fact]
    public async Task EliminarAsync_Exitoso_DeberiaMarcarComoInactivoYGuardar()
    {
        var permiso = CrearPermiso("PERFIL", "ELIMINAR", "tester");
        var idPermiso = permiso.IdPermiso;

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permiso);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(permiso, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _servicio.EliminarAsync(idPermiso, "auditor", CancellationToken.None);

        Assert.False(permiso.Activo);
        _mockRepositorio.Verify(r => r.ActualizarAsync(permiso, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Permiso CrearPermiso(string codigoRecurso, string codigoAccion, string usuario)
    {
        return new Permiso(
            codigoRecurso,
            $"{codigoRecurso} Nombre",
            codigoAccion,
            $"{codigoAccion} Nombre",
            "/api/recurso",
            "descripcion",
            false,
            usuario);
    }
}
