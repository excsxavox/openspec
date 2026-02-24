using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioCatalogos"/>.
/// </summary>
public class ServicioCatalogosPruebasUnitarias
{
    private readonly Mock<ICatalogosGrpcClient> _mockCatalogosGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioCatalogosPruebasUnitarias()
    {
        _mockCatalogosGrpcClient = new Mock<ICatalogosGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioCatalogos(_mockCatalogosGrpcClient.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarse()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task ObtenerValoresEstadoParaFiltroAsync_ConCodigosBuscadosNull_DeberiaRetornarListaVacia()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerValoresEstadoParaFiltroAsync("ESTADO", null!);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockCatalogosGrpcClient.Verify(
            x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerValoresEstadoParaFiltroAsync_ConCodigosBuscadosVacios_DeberiaRetornarListaVacia()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerValoresEstadoParaFiltroAsync(
            "ESTADO",
            new List<string>());
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockCatalogosGrpcClient.Verify(
            x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
