using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Api.PuntosFinales.Menu.v1;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Api.PruebasUnitarias.PuntosFinales.Menu.v1;

/// <summary>
/// Pruebas unitarias para <see cref="MenuControlador"/>.
/// </summary>
public class MenuControladorPruebasUnitarias
{
    private readonly Mock<IObtenerMenuCompletoServicio> _mockObtenerMenuCompletoServicio;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly MenuControlador _controlador;

    public MenuControladorPruebasUnitarias()
    {
        _mockObtenerMenuCompletoServicio = new Mock<IObtenerMenuCompletoServicio>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _controlador = new MenuControlador(
            _mockObtenerMenuCompletoServicio.Object,
            _mockLoggerEventGrid.Object);
    }

    [Fact]
    public void Constructor_ConObtenerMenuCompletoServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MenuControlador(
                null!,
                _mockLoggerEventGrid.Object));

        Assert.Equal("obtenerMenuCompletoServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MenuControlador(
                _mockObtenerMenuCompletoServicio.Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerMenuCompleto_Exitoso_DeberiaRetornarOkConMenu()
    {
        // Arrange
        var menuEsperado = new List<MenuItemDto>
        {
            new MenuItemDto(
                Id: Guid.NewGuid(),
                Codigo: "MENU1",
                Label: "Menú Principal",
                Icon: "home",
                Route: "/home",
                Orden: 1,
                EsVisible: true,
                Children: new List<MenuItemDto>())
        };

        _mockObtenerMenuCompletoServicio
            .Setup(s => s.ObtenerMenuCompletoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(menuEsperado);

        // Act
        var resultado = await _controlador.ObtenerMenuCompleto(CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);

        _mockObtenerMenuCompletoServicio.Verify(
            s => s.ObtenerMenuCompletoAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerMenuCompleto_ConExcepcion_DeberiaRetornarError()
    {
        // Arrange
        _mockObtenerMenuCompletoServicio
            .Setup(s => s.ObtenerMenuCompletoAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error al obtener menú"));

        // Act
        var resultado = await _controlador.ObtenerMenuCompleto(CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);

        _mockLoggerEventGrid.Verify(
            l => l.Error(
                "Error al obtener menu completo",
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerMenuCompleto_ConCancellationTokenCancelado_DeberiaRetornarError()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _mockObtenerMenuCompletoServicio
            .Setup(s => s.ObtenerMenuCompletoAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act
        var resultado = await _controlador.ObtenerMenuCompleto(cts.Token);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);

        _mockLoggerEventGrid.Verify(
            l => l.Error(
                "Error al obtener menu completo",
                It.IsAny<Exception>()),
            Times.Once);
    }
}
