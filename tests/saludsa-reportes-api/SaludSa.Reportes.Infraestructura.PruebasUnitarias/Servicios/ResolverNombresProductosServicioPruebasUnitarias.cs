using Moq;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ResolverNombresProductosServicio"/>.
/// </summary>
public class ResolverNombresProductosServicioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly ResolverNombresProductosServicio _servicio;

    public ResolverNombresProductosServicioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _servicio = new ResolverNombresProductosServicio(_mockDbContextFactory.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResolverNombresProductosServicio(null!));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConValorNull_DeberiaRetornarNull()
    {
        var resultado = await _servicio.ResolverNombresProductosAsync(null, CancellationToken.None);

        Assert.Null(resultado);
        _mockDbContextFactory.Verify(
            f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConValorVacio_DeberiaRetornarValorVacio()
    {
        var resultado = await _servicio.ResolverNombresProductosAsync("", CancellationToken.None);

        Assert.Equal("", resultado);
        _mockDbContextFactory.Verify(
            f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConValorTodos_DeberiaRetornarValorTodos()
    {
        var resultado = await _servicio.ResolverNombresProductosAsync("Todos", CancellationToken.None);

        Assert.Equal("Todos", resultado);
        _mockDbContextFactory.Verify(
            f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConExcepcionDelDbContext_DeberiaPropagarExcepcion()
    {
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _servicio.ResolverNombresProductosAsync("1,2,3", CancellationToken.None));

        Assert.Equal("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _servicio.ResolverNombresProductosAsync("1,2,3", cancellationToken));
    }
}
