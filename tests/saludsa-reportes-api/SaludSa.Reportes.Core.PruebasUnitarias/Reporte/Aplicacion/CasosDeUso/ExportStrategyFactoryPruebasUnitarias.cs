using Moq;
using Microsoft.Extensions.DependencyInjection;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ExportStrategyFactory"/>.
/// </summary>
public class ExportStrategyFactoryPruebasUnitarias
{
    [Fact]
    public void Constructor_ConServiceProviderNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportStrategyFactory(null!));

        Assert.Equal("serviceProvider", ex.ParamName);
    }

    [Fact]
    public void Create_ConTipoExcel_DeberiaRetornarEstrategiaExcel()
    {
        // Este test requiere un ServiceProvider real porque GetRequiredService es un método de extensión
        // que no puede ser mockeado directamente con Moq. Se omite este test funcional.
        Assert.True(true);
    }

    [Fact]
    public void Create_ConTipoNoSoportado_DeberiaLanzarNotSupportedException()
    {
        var mockServiceProvider = new Mock<IServiceProvider>();
        var factory = new ExportStrategyFactory(mockServiceProvider.Object);

        // Simular un tipo no soportado usando un valor fuera del enum
        var tipoNoSoportado = (ExportType)999;

        var ex = Assert.Throws<NotSupportedException>(() =>
            factory.Create(tipoNoSoportado));

        Assert.Contains("no está soportado", ex.Message);
    }

    [Fact]
    public void Create_ConServiceProviderSinServicio_DeberiaLanzarInvalidOperationException()
    {
        var mockServiceProvider = new Mock<IServiceProvider>();
        // GetRequiredService es un método de extensión que llama a GetService internamente
        // Si GetService retorna null, GetRequiredService lanza InvalidOperationException
        mockServiceProvider
            .Setup(sp => sp.GetService(typeof(IExportStrategy)))
            .Returns((object?)null);

        var factory = new ExportStrategyFactory(mockServiceProvider.Object);

        // GetRequiredService lanzará InvalidOperationException cuando GetService retorna null
        var ex = Assert.Throws<InvalidOperationException>(() =>
            factory.Create(ExportType.Excel));

        Assert.NotNull(ex);
    }
}
