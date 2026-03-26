using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Api.PuntosFinales.ComponenteUiPermiso.v1;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Api.PruebasUnitarias.PuntosFinales.ComponenteUiPermiso.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ComponenteUiPermisoControlador"/>.
/// </summary>
public class ComponenteUiPermisoControladorPruebasUnitarias
{
    private readonly Mock<IComponenteUiPermisoServicio> _mockComponenteUiPermisoServicio;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly ComponenteUiPermisoControlador _controlador;

    public ComponenteUiPermisoControladorPruebasUnitarias()
    {
        _mockComponenteUiPermisoServicio = new Mock<IComponenteUiPermisoServicio>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _controlador = new ComponenteUiPermisoControlador(
            _mockComponenteUiPermisoServicio.Object,
            _mockLoggerEventGrid.Object);
    }

    [Fact]
    public void Constructor_ConComponenteUiPermisoServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ComponenteUiPermisoControlador(
                null!,
                _mockLoggerEventGrid.Object));

        Assert.Equal("componenteUiPermisoServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ComponenteUiPermisoControlador(
                _mockComponenteUiPermisoServicio.Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerPermisosPorComponente_Exitoso_DeberiaRetornarOkConPermisos()
    {
        // Arrange
        var idComponenteUI = Guid.NewGuid();
        var permisosEsperados = new List<ComponenteUiPermisoDto>
        {
            new ComponenteUiPermisoDto
            {
                IdComponenteUiPermiso = Guid.NewGuid(),
                IdComponenteUI = idComponenteUI,
                IdPermiso = Guid.NewGuid(),
                Permitido = true,
                Activo = true
            }
        };

        _mockComponenteUiPermisoServicio
            .Setup(s => s.ObtenerPermisosPorComponenteAsync(idComponenteUI, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permisosEsperados);

        // Act
        var resultado = await _controlador.ObtenerPermisosPorComponente(idComponenteUI, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);

        _mockComponenteUiPermisoServicio.Verify(
            s => s.ObtenerPermisosPorComponenteAsync(idComponenteUI, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AsignarPermiso_Exitoso_DeberiaRetornarCreated()
    {
        // Arrange
        var idComponenteUI = Guid.NewGuid();
        var dto = new AsignarPermisoAComponenteDto
        {
            IdPermiso = Guid.NewGuid(),
            Permitido = true
        };

        var relacionCreada = new ComponenteUiPermisoDto
        {
            IdComponenteUiPermiso = Guid.NewGuid(),
            IdComponenteUI = idComponenteUI,
            IdPermiso = dto.IdPermiso,
            Permitido = dto.Permitido,
            Activo = true
        };

        _mockComponenteUiPermisoServicio
            .Setup(s => s.AsignarPermisoAsync(
                idComponenteUI,
                dto,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(relacionCreada);

        // Act
        var resultado = await _controlador.AsignarPermiso(idComponenteUI, dto, CancellationToken.None);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(resultado);
        Assert.NotNull(createdResult.Value);

        _mockComponenteUiPermisoServicio.Verify(
            s => s.AsignarPermisoAsync(
                idComponenteUI,
                dto,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DesasignarPermiso_Exitoso_DeberiaRetornarOk()
    {
        // Arrange
        var idComponenteUI = Guid.NewGuid();
        var idPermiso = Guid.NewGuid();

        _mockComponenteUiPermisoServicio
            .Setup(s => s.DesasignarPermisoAsync(
                idComponenteUI,
                idPermiso,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var resultado = await _controlador.DesasignarPermiso(idComponenteUI, idPermiso, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);

        _mockComponenteUiPermisoServicio.Verify(
            s => s.DesasignarPermisoAsync(
                idComponenteUI,
                idPermiso,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ActualizarPermiso_Exitoso_DeberiaRetornarOk()
    {
        // Arrange
        var idComponenteUI = Guid.NewGuid();
        var idPermiso = Guid.NewGuid();
        var permitido = true;

        var relacionActualizada = new ComponenteUiPermisoDto
        {
            IdComponenteUiPermiso = Guid.NewGuid(),
            IdComponenteUI = idComponenteUI,
            IdPermiso = idPermiso,
            Permitido = permitido,
            Activo = true
        };

        _mockComponenteUiPermisoServicio
            .Setup(s => s.ActualizarPermisoAsync(
                idComponenteUI,
                idPermiso,
                permitido,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(relacionActualizada);

        // Act
        var resultado = await _controlador.ActualizarPermiso(idComponenteUI, idPermiso, permitido, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);

        _mockComponenteUiPermisoServicio.Verify(
            s => s.ActualizarPermisoAsync(
                idComponenteUI,
                idPermiso,
                permitido,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPermisosPorComponente_ConExcepcion_DeberiaRetornarError()
    {
        // Arrange
        var idComponenteUI = Guid.NewGuid();

        _mockComponenteUiPermisoServicio
            .Setup(s => s.ObtenerPermisosPorComponenteAsync(idComponenteUI, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error al obtener permisos"));

        // Act
        var resultado = await _controlador.ObtenerPermisosPorComponente(idComponenteUI, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);

        _mockLoggerEventGrid.Verify(
            l => l.Error(
                "Error al obtener permisos del componente UI",
                It.IsAny<Exception>()),
            Times.Once);
    }
}
