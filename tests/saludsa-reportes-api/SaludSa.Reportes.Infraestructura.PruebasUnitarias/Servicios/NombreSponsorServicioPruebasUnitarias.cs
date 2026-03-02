using Moq;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="NombreSponsorServicio"/>.
/// </summary>
public class NombreSponsorServicioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly NombreSponsorServicio _servicio;

    public NombreSponsorServicioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _servicio = new NombreSponsorServicio(_mockDbContextFactory.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new NombreSponsorServicio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new NombreSponsorServicio(_mockDbContextFactory.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerNombrePorIdAsync_ConSponsorIdNull_DeberiaRetornarNull()
    {
        var resultado = await _servicio.ObtenerNombrePorIdAsync(null, CancellationToken.None);

        Assert.Null(resultado);
        _mockDbContextFactory.Verify(
            f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerNombrePorIdAsync_ConSponsorIdVacio_DeberiaRetornarNull()
    {
        var resultado = await _servicio.ObtenerNombrePorIdAsync("", CancellationToken.None);

        Assert.Null(resultado);
        _mockDbContextFactory.Verify(
            f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerNombrePorIdAsync_ConSponsorIdNoNumerico_DeberiaRetornarNull()
    {
        var resultado = await _servicio.ObtenerNombrePorIdAsync("abc", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombrePorIdAsync_ConExcepcionDelDbContext_DeberiaRetornarNull()
    {
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var resultado = await _servicio.ObtenerNombrePorIdAsync("123", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombrePorIdAsync_ConCancellationTokenCancelado_DeberiaRetornarNull()
    {
        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // El servicio maneja excepciones y retorna null en lugar de propagarlas
        var resultado = await _servicio.ObtenerNombrePorIdAsync("123", cancellationToken);

        Assert.Null(resultado);
    }
}
