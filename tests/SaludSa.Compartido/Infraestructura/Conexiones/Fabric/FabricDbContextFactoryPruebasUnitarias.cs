using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Conexiones.Fabric;

/// <summary>
/// DbContext de prueba para validar FabricDbContextFactory sin conectar a Azure.
/// </summary>
internal sealed class TestFabricDbContext : DbContext
{
    public TestFabricDbContext(DbContextOptions<TestFabricDbContext> options)
        : base(options)
    {
    }
}

/// <summary>
/// Pruebas unitarias para <see cref="FabricDbContextFactory{TContext}"/>.
/// Solo se prueban las validaciones del constructor (no se invoca Azure).
/// </summary>
public class FabricDbContextFactoryPruebasUnitarias
{
    private static Func<DbContextOptions<TestFabricDbContext>, TestFabricDbContext> CrearFactory()
    {
        return options => new TestFabricDbContext(options);
    }

    [Fact]
    public void Constructor_ConOptionsNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FabricDbContextFactory<TestFabricDbContext>(null!, CrearFactory(), null));

        Assert.Equal("options", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var options = new FabricConnectionOptions
        {
            Server = "servidor",
            Database = "basedatos",
            UseManagedIdentity = true
        };

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FabricDbContextFactory<TestFabricDbContext>(options, null!, null));

        Assert.Equal("contextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServerVacio_DeberiaLanzarArgumentException()
    {
        var options = new FabricConnectionOptions
        {
            Server = "",
            Database = "basedatos",
            UseManagedIdentity = true
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            new FabricDbContextFactory<TestFabricDbContext>(options, CrearFactory(), null));

        Assert.Equal("options", ex.ParamName);
        Assert.Contains("Server", ex.Message);
    }

    [Fact]
    public void Constructor_ConServerSoloEspacios_DeberiaLanzarArgumentException()
    {
        var options = new FabricConnectionOptions
        {
            Server = "   ",
            Database = "basedatos",
            UseManagedIdentity = true
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            new FabricDbContextFactory<TestFabricDbContext>(options, CrearFactory(), null));

        Assert.Equal("options", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConDatabaseVacio_DeberiaLanzarArgumentException()
    {
        var options = new FabricConnectionOptions
        {
            Server = "servidor",
            Database = "",
            UseManagedIdentity = true
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            new FabricDbContextFactory<TestFabricDbContext>(options, CrearFactory(), null));

        Assert.Equal("options", ex.ParamName);
        Assert.Contains("Database", ex.Message);
    }

    [Fact]
    public void Constructor_ConClientSecretYTenantIdVacio_DeberiaLanzarArgumentException()
    {
        var options = new FabricConnectionOptions
        {
            Server = "servidor",
            Database = "basedatos",
            UseManagedIdentity = false,
            ClientSecret = "secret",
            TenantId = "",
            ClientId = "client"
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            new FabricDbContextFactory<TestFabricDbContext>(options, CrearFactory(), null));

        Assert.Equal("options", ex.ParamName);
        Assert.Contains("TenantId", ex.Message);
    }

    [Fact]
    public void Constructor_ConClientSecretYClientIdVacio_DeberiaLanzarArgumentException()
    {
        var options = new FabricConnectionOptions
        {
            Server = "servidor",
            Database = "basedatos",
            UseManagedIdentity = false,
            ClientSecret = "secret",
            TenantId = "tenant",
            ClientId = ""
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            new FabricDbContextFactory<TestFabricDbContext>(options, CrearFactory(), null));

        Assert.Equal("options", ex.ParamName);
        Assert.Contains("ClientId", ex.Message);
    }

    [Fact]
    public void Constructor_ConOpcionesValidasYUseManagedIdentity_DeberiaCrearInstancia()
    {
        var options = new FabricConnectionOptions
        {
            Server = "servidor.eastus2.azure.fabric.microsoft.com",
            Database = "basedatos",
            UseManagedIdentity = true
        };

        var factory = new FabricDbContextFactory<TestFabricDbContext>(options, CrearFactory(), null);

        Assert.NotNull(factory);
    }

    [Fact]
    public void Constructor_ConServicePrincipalClientSecret_DeberiaCrearInstancia()
    {
        var options = new FabricConnectionOptions
        {
            Server = "servidor.database.windows.net",
            Database = "basedatos",
            UseManagedIdentity = false,
            ClientId = "client-id",
            TenantId = "tenant-id",
            ClientSecret = "client-secret"
        };

        var factory = new FabricDbContextFactory<TestFabricDbContext>(options, CrearFactory(), null);

        Assert.NotNull(factory);
    }

    [Fact]
    public void Constructor_SinManagedIdentityNiClientSecret_DeberiaCrearInstanciaConDefaultAzureCredential()
    {
        var options = new FabricConnectionOptions
        {
            Server = "servidor.database.windows.net",
            Database = "basedatos",
            UseManagedIdentity = false
        };

        var factory = new FabricDbContextFactory<TestFabricDbContext>(options, CrearFactory(), null);

        Assert.NotNull(factory);
    }
}
