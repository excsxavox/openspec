using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Clientes;

/// <summary>
/// Pruebas unitarias para la extensión <see cref="AffinityClienteExtensions"/>.
/// </summary>
public class AffinityClienteExtensionsPruebasUnitarias
{
    [Fact]
    public void AgregarAffinityCliente_DeberiaRegistrarServicios()
    {
        var services = new ServiceCollection();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync("Affinity--Username"))
            .ReturnsAsync("usuario-test");
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync("Affinity--Password"))
            .ReturnsAsync("password-test");
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync("Affinity--BaseUrl"))
            .ReturnsAsync("https://affinity.test/api");
        services.AddSingleton(mockKeyVault.Object);
        services.AddSingleton(new Mock<ILoggerPort>().Object);
        var config = new ConfigurationBuilder().Build();

        var result = services.AgregarAffinityCliente(config);

        Assert.Same(services, result);
        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<AffinityClienteOptions>>().Value;
        Assert.Equal("usuario-test", options.Username);
        Assert.Equal("password-test", options.Password);
        Assert.Equal("https://affinity.test/api", options.BaseUrl);
    }

    [Fact]
    public void AgregarAffinityCliente_CuandoKeyVaultFalla_DeberiaUsarConfiguracion()
    {
        var services = new ServiceCollection();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("Key Vault no disponible"));
        services.AddSingleton(mockKeyVault.Object);
        services.AddSingleton(new Mock<ILoggerPort>().Object);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Affinity:Username"] = "usuario-fallback",
                ["Affinity:Password"] = "password-fallback",
                ["Affinity:BaseUrl"] = "https://affinity-fallback.test/api"
            })
            .Build();

        services.AgregarAffinityCliente(config);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<AffinityClienteOptions>>().Value;
        Assert.Equal("usuario-fallback", options.Username);
        Assert.Equal("password-fallback", options.Password);
        Assert.Equal("https://affinity-fallback.test/api", options.BaseUrl);
    }

    [Fact]
    public void AgregarAffinityCliente_CuandoKeyVaultRetornaVacio_BaseUrlUsaConfiguracion()
    {
        var services = new ServiceCollection();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync(string.Empty);
        services.AddSingleton(mockKeyVault.Object);
        services.AddSingleton(new Mock<ILoggerPort>().Object);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Affinity:BaseUrl"] = "https://affinity-config.test/api"
            })
            .Build();

        services.AgregarAffinityCliente(config);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<AffinityClienteOptions>>().Value;
        Assert.Equal(string.Empty, options.Username);
        Assert.Equal(string.Empty, options.Password);
        Assert.Equal("https://affinity-config.test/api", options.BaseUrl);
    }

    [Fact]
    public void AgregarAffinityCliente_ConNombresSecretosPersonalizados_DeberiaUsarClaveConfig()
    {
        var services = new ServiceCollection();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync("MiSecreto--Username"))
            .ReturnsAsync("usuario-custom");
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync("MiSecreto--Password"))
            .ReturnsAsync("password-custom");
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync("MiSecreto--BaseUrl"))
            .ReturnsAsync("https://custom-affinity.test/api");
        services.AddSingleton(mockKeyVault.Object);
        services.AddSingleton(new Mock<ILoggerPort>().Object);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KeyVault:AffinityUsernameSecret"] = "MiSecreto--Username",
                ["KeyVault:AffinityPasswordSecret"] = "MiSecreto--Password",
                ["KeyVault:AffinityBaseUrlSecret"] = "MiSecreto--BaseUrl"
            })
            .Build();

        services.AgregarAffinityCliente(config);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<AffinityClienteOptions>>().Value;
        Assert.Equal("usuario-custom", options.Username);
        Assert.Equal("password-custom", options.Password);
        Assert.Equal("https://custom-affinity.test/api", options.BaseUrl);
        mockKeyVault.Verify(k => k.ObtenerSecretoAsync("MiSecreto--Username"), Times.Once);
        mockKeyVault.Verify(k => k.ObtenerSecretoAsync("MiSecreto--Password"), Times.Once);
        mockKeyVault.Verify(k => k.ObtenerSecretoAsync("MiSecreto--BaseUrl"), Times.Once);
    }

    [Fact]
    public void AgregarAffinityCliente_DeberiaRegistrarClienteHttp()
    {
        var services = new ServiceCollection();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync("https://affinity.test/api");
        services.AddSingleton(mockKeyVault.Object);
        services.AddSingleton(new Mock<ILoggerPort>().Object);
        var config = new ConfigurationBuilder().Build();

        services.AgregarAffinityCliente(config);

        var provider = services.BuildServiceProvider();
        var cliente = provider.GetRequiredService<IAffinityClientePort>();
        Assert.NotNull(cliente);
    }
}
