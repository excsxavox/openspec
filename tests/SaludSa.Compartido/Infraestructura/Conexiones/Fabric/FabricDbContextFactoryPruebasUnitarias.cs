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
}
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.PruebasUnitarias.Aplicacion.Helpers;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Conexiones.Fabric;

/// <summary>
/// Pruebas unitarias para <see cref="FabricDbContextFactory{TContext}"/>.
/// </summary>
public class FabricDbContextFactoryPruebasUnitarias
{
    private static FabricConnectionOptions CrearOpcionesValidasManagedIdentity()
    {
        return new FabricConnectionOptions
        {
            Server = "servidor.database.windows.net",
            Database = "BasePrueba",
            UseManagedIdentity = true
        };
    }

    private static Func<DbContextOptions<ContextoPruebaCount>, ContextoPruebaCount> CrearFactory()
    {
        return opts => new ContextoPruebaCount(opts);
    }

    [Fact]
    public void Constructor_OpcionesNulas_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FabricDbContextFactory<ContextoPruebaCount>(null!, CrearFactory()));
        Assert.Equal("options", ex.ParamName);
    }

    [Fact]
    public void Constructor_ContextFactoryNulo_DeberiaLanzarArgumentNullException()
    {
        var opciones = CrearOpcionesValidasManagedIdentity();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FabricDbContextFactory<ContextoPruebaCount>(opciones, null!));
        Assert.Equal("contextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ServerVacio_DeberiaLanzarArgumentException()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "",
            Database = "BasePrueba",
            UseManagedIdentity = true
        };
        var ex = Assert.Throws<ArgumentException>(() =>
            new FabricDbContextFactory<ContextoPruebaCount>(opciones, CrearFactory()));
        Assert.Equal("options", ex.ParamName);
        Assert.Contains("Server es requerido", ex.Message);
    }

    [Fact]
    public void Constructor_ServerSoloEspacios_DeberiaLanzarArgumentException()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "   ",
            Database = "BasePrueba",
            UseManagedIdentity = true
        };
        var ex = Assert.Throws<ArgumentException>(() =>
            new FabricDbContextFactory<ContextoPruebaCount>(opciones, CrearFactory()));
        Assert.Equal("options", ex.ParamName);
    }

    [Fact]
    public void Constructor_DatabaseVacio_DeberiaLanzarArgumentException()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor",
            Database = "",
            UseManagedIdentity = true
        };
        var ex = Assert.Throws<ArgumentException>(() =>
            new FabricDbContextFactory<ContextoPruebaCount>(opciones, CrearFactory()));
        Assert.Equal("options", ex.ParamName);
        Assert.Contains("Database es requerido", ex.Message);
    }

    [Fact]
    public void Constructor_ServicePrincipalSinTenantId_DeberiaLanzarArgumentException()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor",
            Database = "base",
            UseManagedIdentity = false,
            ClientSecret = "secret",
            TenantId = "",
            ClientId = "client-id"
        };
        var ex = Assert.Throws<ArgumentException>(() =>
            new FabricDbContextFactory<ContextoPruebaCount>(opciones, CrearFactory()));
        Assert.Equal("options", ex.ParamName);
        Assert.Contains("TenantId es requerido", ex.Message);
    }

    [Fact]
    public void Constructor_ServicePrincipalSinClientId_DeberiaLanzarArgumentException()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor",
            Database = "base",
            UseManagedIdentity = false,
            ClientSecret = "secret",
            TenantId = "tenant-id",
            ClientId = ""
        };
        var ex = Assert.Throws<ArgumentException>(() =>
            new FabricDbContextFactory<ContextoPruebaCount>(opciones, CrearFactory()));
        Assert.Equal("options", ex.ParamName);
        Assert.Contains("ClientId es requerido", ex.Message);
    }

    [Fact]
    public void Constructor_OpcionesValidasConManagedIdentity_DeberiaCrearInstancia()
    {
        var opciones = CrearOpcionesValidasManagedIdentity();
        var sut = new FabricDbContextFactory<ContextoPruebaCount>(opciones, CrearFactory());
        Assert.NotNull(sut);
    }
}
