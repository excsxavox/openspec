using AutoMapper;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Infraestructura.Repositorios;

/// <summary>
/// Pruebas unitarias para RequerimientosRepositorio.
/// Nota: Las pruebas de integración con Entity Framework requieren un contexto real o in-memory.
/// Estas pruebas se enfocan en validación de parámetros y manejo de excepciones.
/// </summary>
public class RequerimientosRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<IMapper> _mockMapper;
    private readonly RequerimientosRepositorio _repositorio;

    public RequerimientosRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockMapper = new Mock<IMapper>();
        _repositorio = new RequerimientosRepositorio(_mockDbContextFactory.Object, _mockMapper.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new RequerimientosRepositorio(null!, _mockMapper.Object));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMapperNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new RequerimientosRepositorio(_mockDbContextFactory.Object, null!));
        Assert.Equal("mapper", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        // Arrange & Act
        var repositorio = new RequerimientosRepositorio(_mockDbContextFactory.Object, _mockMapper.Object);

        // Assert
        Assert.NotNull(repositorio);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "fecha inválida"
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _repositorio.ConsultarRequerimientosAsync(request, 1, 10));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFechaDesdeInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "fecha inválida"
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _repositorio.ConsultarRequerimientosAsync(request, 1, 10));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConExcepcionDelDbContext_DeberiaLanzarExcepcion()
    {
        // Arrange
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarRequerimientosAsync(request, 1, 10));
        
        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "fecha inválida"
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _repositorio.ConsultarRequerimientosParaExportarAsync(request));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFechaDesdeInvalida_DeberiaLanzarArgumentException()
    {
        // Arrange
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "fecha inválida"
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _repositorio.ConsultarRequerimientosParaExportarAsync(request));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConExcepcionDelDbContext_DeberiaLanzarExcepcion()
    {
        // Arrange
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarRequerimientosParaExportarAsync(request));
        
        Assert.Contains("Error de conexión", ex.Message);
    }
}
