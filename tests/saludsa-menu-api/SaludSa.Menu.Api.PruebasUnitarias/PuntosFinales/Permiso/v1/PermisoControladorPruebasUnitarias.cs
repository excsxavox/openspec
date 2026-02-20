using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Api.PuntosFinales.Permiso.v1;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Api.PruebasUnitarias.PuntosFinales.Permiso.v1;

/// <summary>
/// Pruebas unitarias para <see cref="PermisoControlador"/>.
/// </summary>
public class PermisoControladorPruebasUnitarias
{
    private readonly Mock<IPermisoServicio> _mockPermisoServicio;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly PermisoControlador _controlador;

    public PermisoControladorPruebasUnitarias()
    {
        _mockPermisoServicio = new Mock<IPermisoServicio>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _controlador = new PermisoControlador(
            _mockPermisoServicio.Object,
            _mockLoggerEventGrid.Object);
    }

    [Fact]
    public void Constructor_ConPermisoServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PermisoControlador(
                null!,
                _mockLoggerEventGrid.Object));

        Assert.Equal("permisoServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new PermisoControlador(
                _mockPermisoServicio.Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerTodos_Exitoso_DeberiaRetornarOkConPermisos()
    {
        // Arrange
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

        _mockPermisoServicio
            .Setup(s => s.ObtenerTodosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisosEsperados);

        // Act
        var resultado = await _controlador.ObtenerTodos(CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);

        _mockPermisoServicio.Verify(
            s => s.ObtenerTodosAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPorId_Exitoso_DeberiaRetornarOkConPermiso()
    {
        // Arrange
        var idPermiso = Guid.NewGuid();
        var permisoEsperado = new PermisoDto
        {
            IdPermiso = idPermiso,
            CodigoRecurso = "USUARIO",
            NombreRecurso = "Usuario",
            CodigoAccion = "LEER",
            NombreAccion = "Leer",
            Activo = true
        };

        _mockPermisoServicio
            .Setup(s => s.ObtenerPorIdAsync(idPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisoEsperado);

        // Act
        var resultado = await _controlador.ObtenerPorId(idPermiso, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);

        _mockPermisoServicio.Verify(
            s => s.ObtenerPorIdAsync(idPermiso, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPorId_NoEncontrado_DeberiaRetornarNotFound()
    {
        // Arrange
        var idPermiso = Guid.NewGuid();

        _mockPermisoServicio
            .Setup(s => s.ObtenerPorIdAsync(idPermiso, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PermisoDto?)null);

        // Act
        var resultado = await _controlador.ObtenerPorId(idPermiso, CancellationToken.None);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(resultado);
        Assert.NotNull(notFoundResult.Value);
    }

    [Fact]
    public async Task ObtenerPorCodigoRecurso_Exitoso_DeberiaRetornarOkConPermisos()
    {
        // Arrange
        var codigoRecurso = "USUARIO";
        var permisosEsperados = new List<PermisoDto>
        {
            new PermisoDto
            {
                IdPermiso = Guid.NewGuid(),
                CodigoRecurso = codigoRecurso,
                NombreRecurso = "Usuario",
                CodigoAccion = "LEER",
                NombreAccion = "Leer",
                Activo = true
            }
        };

        _mockPermisoServicio
            .Setup(s => s.ObtenerPorCodigoRecursoAsync(codigoRecurso, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisosEsperados);

        // Act
        var resultado = await _controlador.ObtenerPorCodigoRecurso(codigoRecurso, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);

        _mockPermisoServicio.Verify(
            s => s.ObtenerPorCodigoRecursoAsync(codigoRecurso, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Crear_Exitoso_DeberiaRetornarCreated()
    {
        // Arrange
        var dto = new CrearPermisoDto
        {
            CodigoRecurso = "USUARIO",
            NombreRecurso = "Usuario",
            CodigoAccion = "LEER",
            NombreAccion = "Leer"
        };

        var permisoCreado = new PermisoDto
        {
            IdPermiso = Guid.NewGuid(),
            CodigoRecurso = dto.CodigoRecurso,
            NombreRecurso = dto.NombreRecurso,
            CodigoAccion = dto.CodigoAccion,
            NombreAccion = dto.NombreAccion,
            Activo = true
        };

        _mockPermisoServicio
            .Setup(s => s.CrearAsync(dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisoCreado);

        // Act
        var resultado = await _controlador.Crear(dto, CancellationToken.None);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(resultado);
        Assert.NotNull(createdResult.Value);

        _mockPermisoServicio.Verify(
            s => s.CrearAsync(dto, It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Actualizar_Exitoso_DeberiaRetornarOk()
    {
        // Arrange
        var idPermiso = Guid.NewGuid();
        var dto = new ActualizarPermisoDto
        {
            NombreRecurso = "Usuario Actualizado",
            NombreAccion = "Leer Actualizado"
        };

        var permisoActualizado = new PermisoDto
        {
            IdPermiso = idPermiso,
            CodigoRecurso = "USUARIO",
            NombreRecurso = dto.NombreRecurso,
            CodigoAccion = "LEER",
            NombreAccion = dto.NombreAccion,
            Activo = true
        };

        _mockPermisoServicio
            .Setup(s => s.ActualizarAsync(idPermiso, dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisoActualizado);

        // Act
        var resultado = await _controlador.Actualizar(idPermiso, dto, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);

        _mockPermisoServicio.Verify(
            s => s.ActualizarAsync(idPermiso, dto, It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Eliminar_Exitoso_DeberiaRetornarOk()
    {
        // Arrange
        var idPermiso = Guid.NewGuid();

        _mockPermisoServicio
            .Setup(s => s.EliminarAsync(idPermiso, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var resultado = await _controlador.Eliminar(idPermiso, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);

        _mockPermisoServicio.Verify(
            s => s.EliminarAsync(idPermiso, It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerTodos_ConExcepcion_DeberiaRetornarError()
    {
        // Arrange
        _mockPermisoServicio
            .Setup(s => s.ObtenerTodosAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error al obtener permisos"));

        // Act
        var resultado = await _controlador.ObtenerTodos(CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);

        _mockLoggerEventGrid.Verify(
            l => l.Error(
                "Error al obtener permisos",
                It.IsAny<Exception>()),
            Times.Once);
    }
}
