using Moq;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using Reportes.Infraestructura.Data;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="AlertasRepositorio"/>.
/// </summary>
public class AlertasRepositorioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasRepositorio(null!, mockLogger.Object));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasRepositorio(mockFactory.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }
}
