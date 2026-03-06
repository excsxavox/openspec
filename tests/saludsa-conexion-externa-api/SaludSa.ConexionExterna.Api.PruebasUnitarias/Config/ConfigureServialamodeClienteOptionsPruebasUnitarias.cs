using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.ConexionExterna.Api.Config;
using SaludSa.ConexionExterna.Core.Aplicacion.Config;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.ConexionExterna.Api.PruebasUnitarias.Config;

/// <summary>
/// Pruebas unitarias para <see cref="ConfigureServialamodeClienteOptions"/>.
/// </summary>
public class ConfigureServialamodeClienteOptionsPruebasUnitarias
{
    [Fact]
    public void Constructor_ConKeyVaultNull_DeberiaLanzarArgumentNullException()
    {
        var config = new Mock<IConfiguration>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConfigureServialamodeClienteOptions(null!, config.Object));
        Assert.Equal("keyVault", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var keyVault = new Mock<IServicioKeyVault>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConfigureServialamodeClienteOptions(keyVault.Object, null!));
        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Configure_CuandoSecretNameNoConfigurado_DeberiaLanzarInvalidOperationException()
    {
        var keyVault = new Mock<IServicioKeyVault>();
        var config = new Mock<IConfiguration>();
        config.Setup(c => c["KeyVault:ServialamodeBaseUrlSecret"]).Returns((string?)null);

        var configurador = new ConfigureServialamodeClienteOptions(keyVault.Object, config.Object);
        var options = new ServialamodeClienteOptions();

        var ex = Assert.Throws<InvalidOperationException>(() => configurador.Configure(options));
        Assert.Contains("KeyVault:ServialamodeBaseUrlSecret", ex.Message);
    }

    [Fact]
    public void Configure_CuandoKeyVaultRetornaUrl_DeberiaAsignarBaseUrl()
    {
        var keyVault = new Mock<IServicioKeyVault>();
        keyVault.Setup(k => k.ObtenerSecretoAsync("mi-secreto")).ReturnsAsync("https://servialamo.example.com");
        var config = new Mock<IConfiguration>();
        config.Setup(c => c["KeyVault:ServialamodeBaseUrlSecret"]).Returns("mi-secreto");

        var configurador = new ConfigureServialamodeClienteOptions(keyVault.Object, config.Object);
        var options = new ServialamodeClienteOptions();

        configurador.Configure(options);

        Assert.Equal("https://servialamo.example.com", options.BaseUrl);
    }

    [Fact]
    public void Configure_CuandoKeyVaultRetornaNull_DeberiaAsignarCadenaVacia()
    {
        var keyVault = new Mock<IServicioKeyVault>();
        string? secretoNulo = null;
#pragma warning disable CS8620 // Nullability: el mock devuelve Task<string?> correctamente en tiempo de ejecución
        keyVault.Setup(k => k.ObtenerSecretoAsync("mi-secreto")).ReturnsAsync(secretoNulo);
#pragma warning restore CS8620
        var config = new Mock<IConfiguration>();
        config.Setup(c => c["KeyVault:ServialamodeBaseUrlSecret"]).Returns("mi-secreto");

        var configurador = new ConfigureServialamodeClienteOptions(keyVault.Object, config.Object);
        var options = new ServialamodeClienteOptions();

        configurador.Configure(options);

        Assert.Equal(string.Empty, options.BaseUrl);
    }
}
