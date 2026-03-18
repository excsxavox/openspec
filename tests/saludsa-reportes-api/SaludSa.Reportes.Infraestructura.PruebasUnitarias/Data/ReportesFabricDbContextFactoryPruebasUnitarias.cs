using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Infraestructura.Data;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Data;

/// <summary>
/// Pruebas unitarias para <see cref="ReportesFabricDbContextFactory"/>.
/// Solo se prueban validaciones del constructor (no se invoca Azure ni se crea DbContext real).
/// </summary>
public class ReportesFabricDbContextFactoryPruebasUnitarias
{
    [Fact]
    public void Constructor_ConOptionsNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReportesFabricDbContextFactory(null!, null));

        Assert.Equal("options", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServerVacio_DeberiaLanzarArgumentException()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "",
            Database = "baseReportes",
            UseManagedIdentity = true
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            new ReportesFabricDbContextFactory(opciones));

        Assert.Equal("options", ex.ParamName);
        Assert.Contains("Server", ex.Message);
    }

    [Fact]
    public void Constructor_ConServerSoloEspacios_DeberiaLanzarArgumentException()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "   ",
            Database = "baseReportes",
            UseManagedIdentity = true
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            new ReportesFabricDbContextFactory(opciones));

        Assert.Equal("options", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConDatabaseVacio_DeberiaLanzarArgumentException()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor.eastus2.azure.fabric.microsoft.com",
            Database = "",
            UseManagedIdentity = true
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            new ReportesFabricDbContextFactory(opciones));

        Assert.Equal("options", ex.ParamName);
        Assert.Contains("Database", ex.Message);
    }

    [Fact]
    public void Constructor_ConOpcionesValidasYUseManagedIdentity_DeberiaCrearInstancia()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor.eastus2.azure.fabric.microsoft.com",
            Database = "baseReportes",
            UseManagedIdentity = true
        };

        var fabrica = new ReportesFabricDbContextFactory(opciones);

        Assert.NotNull(fabrica);
    }

    [Fact]
    public void Constructor_ConDatabaseLakehouseNexsaConfigurado_DeberiaCrearInstancia()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor.eastus2.azure.fabric.microsoft.com",
            Database = "baseReportes",
            DatabaseLakehouseNexsa = "LAKEHOUSE_NEXSA",
            UseManagedIdentity = true
        };

        var fabrica = new ReportesFabricDbContextFactory(opciones);

        Assert.NotNull(fabrica);
    }

    [Fact]
    public void Constructor_ConLogger_DeberiaAceptarLoggerOpcional()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor",
            Database = "baseReportes",
            UseManagedIdentity = true
        };
        var mockLogger = new Mock<ILogger<ReportesFabricDbContextFactory>>();

        var fabrica = new ReportesFabricDbContextFactory(opciones, mockLogger.Object);

        Assert.NotNull(fabrica);
    }
}
