using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Infraestructura.DbContext;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.DbContext;

/// <summary>
/// Pruebas unitarias para <see cref="VentasDbContextFactory"/>.
/// </summary>
public class VentasDbContextFactoryPruebasUnitarias
{
    private const string NombreSecreto = "VentasConnection-Test";
    private const string CadenaConexion = "Server=(localdb)\\mssqllocaldb;Database=VentasTest;Trusted_Connection=True;";

    [Fact]
    public void Constructor_ConServicioKeyVaultNull_DeberiaLanzarArgumentNullException()
    {
        var config = CrearConfiguracion();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentasDbContextFactory(null!, config));

        Assert.Equal("servicioKeyVault", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentasDbContextFactory(mockKeyVault.Object, null!));

        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Constructor_SinNombreSecretoEnConfig_DeberiaLanzarInvalidOperationException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var configDict = new Dictionary<string, string?>();
        var config = new ConfigurationBuilder().AddInMemoryCollection(configDict).Build();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            new VentasDbContextFactory(mockKeyVault.Object, config));

        Assert.Contains("VentasConnectionSecret", ex.Message);
    }

    [Fact]
    public void CreateDbContext_SinConfiguracionDI_DeberiaLanzarInvalidOperationException()
    {
        var factory = new VentasDbContextFactory();

        var ex = Assert.Throws<InvalidOperationException>(() => factory.CreateDbContext());

        Assert.Contains("configurado correctamente", ex.Message);
    }

    [Fact]
    public async Task CreateDbContextAsync_ConConfiguracionDI_DeberiaRetornarContexto()
    {
        var (mockKeyVault, config) = CrearMocks();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(NombreSecreto))
            .ReturnsAsync(CadenaConexion);

        var factory = new VentasDbContextFactory(mockKeyVault.Object, config);

        var context = await factory.CreateDbContextAsync();

        Assert.NotNull(context);
        context.Dispose();
    }

    [Fact]
    public void CreateDbContext_ConConfiguracionDI_DeberiaInvocarCreateDbContextAsync()
    {
        var (mockKeyVault, config) = CrearMocks();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(NombreSecreto))
            .ReturnsAsync(CadenaConexion);

        var factory = new VentasDbContextFactory(mockKeyVault.Object, config);

        var context = factory.CreateDbContext();

        Assert.NotNull(context);
        context.Dispose();
    }

    [Fact]
    public async Task CreateDbContextAsync_CuandoKeyVaultRetornaCadenaVacia_DeberiaLanzarInvalidOperationException()
    {
        var (mockKeyVault, config) = CrearMocks();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(NombreSecreto))
            .ReturnsAsync((string?)"");

        var factory = new VentasDbContextFactory(mockKeyVault.Object, config);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            factory.CreateDbContextAsync());

        Assert.Contains("vacío", ex.Message);
    }

    private static IConfiguration CrearConfiguracion()
    {
        var configDict = new Dictionary<string, string?>
        {
            ["KeyVault:VentasConnectionSecret"] = NombreSecreto
        };
        return new ConfigurationBuilder().AddInMemoryCollection(configDict).Build();
    }

    private static (Mock<IServicioKeyVault>, IConfiguration) CrearMocks()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var config = CrearConfiguracion();
        return (mockKeyVault, config);
    }
}
