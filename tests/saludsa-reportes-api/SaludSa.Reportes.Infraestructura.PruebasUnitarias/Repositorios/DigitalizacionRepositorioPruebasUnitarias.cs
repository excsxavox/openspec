using AutoMapper;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="DigitalizacionRepositorio"/>.
/// </summary>
public class DigitalizacionRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<IMapper> _mockMapper;
    private readonly DigitalizacionRepositorio _repositorio;

    public DigitalizacionRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockMapper = new Mock<IMapper>();
        _repositorio = new DigitalizacionRepositorio(
            _mockDbContextFactory.Object,
            _mockMapper.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionRepositorio(null!, _mockMapper.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMapperNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionRepositorio(_mockDbContextFactory.Object, null!));

        Assert.Equal("mapper", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarDigitalizacionAsync_ConExcepcionDelDbContext_DeberiaPropagarExcepcion()
    {
        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarDigitalizacionAsync(request, 1, 25, CancellationToken.None));

        Assert.Equal("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarDigitalizacionParaExportarAsync_ConExcepcionDelDbContext_DeberiaPropagarExcepcion()
    {
        var request = new ReporteDigitalizacionExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarDigitalizacionParaExportarAsync(request, CancellationToken.None));

        Assert.Equal("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarDigitalizacionAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarDigitalizacionAsync(request, 1, 25, cancellationToken));
    }
}
