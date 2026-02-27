using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Conexiones.Fabric;

/// <summary>
/// Pruebas unitarias para <see cref="FabricSqlConnectionFactory"/>.
/// </summary>
public class FabricSqlConnectionFactoryPruebasUnitarias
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

    [Fact]
    public void Constructor_OpcionesNulas_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FabricSqlConnectionFactory(null!));
        Assert.Equal("options", ex.ParamName);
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
            new FabricSqlConnectionFactory(opciones));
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
            new FabricSqlConnectionFactory(opciones));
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
            new FabricSqlConnectionFactory(opciones));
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
            new FabricSqlConnectionFactory(opciones));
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
            new FabricSqlConnectionFactory(opciones));
        Assert.Equal("options", ex.ParamName);
        Assert.Contains("ClientId es requerido", ex.Message);
    }

    [Fact]
    public void Constructor_OpcionesValidasConManagedIdentity_DeberiaCrearInstancia()
    {
        var opciones = CrearOpcionesValidasManagedIdentity();
        var sut = new FabricSqlConnectionFactory(opciones);
        Assert.NotNull(sut);
    }

    [Fact]
    public void Constructor_ConServicePrincipalClientSecret_DeberiaCrearInstancia()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor.database.windows.net",
            Database = "base",
            UseManagedIdentity = false,
            ClientId = "client-id",
            TenantId = "tenant-id",
            ClientSecret = "client-secret"
        };

        var sut = new FabricSqlConnectionFactory(opciones);

        Assert.NotNull(sut);
    }

    [Fact]
    public void Constructor_SinManagedIdentityNiClientSecret_DeberiaCrearInstanciaConDefaultAzureCredential()
    {
        var opciones = new FabricConnectionOptions
        {
            Server = "servidor.database.windows.net",
            Database = "base",
            UseManagedIdentity = false
        };

        var sut = new FabricSqlConnectionFactory(opciones);

        Assert.NotNull(sut);
    }
}
