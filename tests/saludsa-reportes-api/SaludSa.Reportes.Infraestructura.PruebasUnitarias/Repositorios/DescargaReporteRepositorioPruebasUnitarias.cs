using Microsoft.EntityFrameworkCore;
using Moq;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="DescargaReporteRepositorio"/>.
/// Nota: Este repositorio usa un DbContext concreto que no puede ser mockeado fácilmente con Moq.
/// Solo se prueban validaciones de constructor.
/// </summary>
public class DescargaReporteRepositorioPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;

    public DescargaReporteRepositorioPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConContextoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DescargaReporteRepositorio(null!, _mockLogger.Object));

        Assert.Equal("contexto", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        // Usamos InMemoryDatabase para crear un DbContext real para la prueba
        var options = new DbContextOptionsBuilder<ReportesDescargasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        
        using var tempContext = new ReportesDescargasDbContext(options);
        
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DescargaReporteRepositorio(tempContext, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }
}
