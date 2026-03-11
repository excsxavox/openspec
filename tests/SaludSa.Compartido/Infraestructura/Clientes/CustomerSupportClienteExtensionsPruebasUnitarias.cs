using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Clientes;

/// <summary>
/// Pruebas unitarias para la extensión <see cref="CustomerSupportClienteExtensions"/>.
/// </summary>
public class CustomerSupportClienteExtensionsPruebasUnitarias
{
    [Fact]
    public void AgregarCustomerSupportCliente_DeberiaRegistrarServicios()
    {
        var services = new ServiceCollection();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync("https://customer-support.test");
        services.AddSingleton(mockKeyVault.Object);
        services.AddSingleton(new Mock<ILoggerPort>().Object);
        var config = new ConfigurationBuilder().Build();

        var result = services.AgregarCustomerSupportCliente(config);

        Assert.Same(services, result);
        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<CustomerSupportClienteOptions>>().Value;
        Assert.Equal("https://customer-support.test", options.BaseUrl);
    }

    [Fact]
    public void AgregarCustomerSupportCliente_CuandoKeyVaultFalla_DeberiaUsarConfiguracion()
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
                ["CustomerSupport:BaseUrl"] = "https://fallback-config.test"
            })
            .Build();

        services.AgregarCustomerSupportCliente(config);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<CustomerSupportClienteOptions>>().Value;
        Assert.Equal("https://fallback-config.test", options.BaseUrl);
    }

    [Fact]
    public void AgregarCustomerSupportCliente_CuandoKeyVaultRetornaVacio_DeberiaUsarConfiguracion()
    {
        var services = new ServiceCollection();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync("");
        services.AddSingleton(mockKeyVault.Object);
        services.AddSingleton(new Mock<ILoggerPort>().Object);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CustomerSupport:BaseUrl"] = "https://config-url.test"
            })
            .Build();

        services.AgregarCustomerSupportCliente(config);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<CustomerSupportClienteOptions>>().Value;
        Assert.Equal("https://config-url.test", options.BaseUrl);
    }

    [Fact]
    public void AgregarCustomerSupportCliente_ConNombreSecretoPersonalizado_DeberiaUsarClaveConfig()
    {
        var services = new ServiceCollection();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync("MiSecreto--BaseUrl"))
            .ReturnsAsync("https://custom-secret.test");
        services.AddSingleton(mockKeyVault.Object);
        services.AddSingleton(new Mock<ILoggerPort>().Object);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KeyVault:CustomerSupportBaseUrlSecret"] = "MiSecreto--BaseUrl"
            })
            .Build();

        services.AgregarCustomerSupportCliente(config);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<CustomerSupportClienteOptions>>().Value;
        Assert.Equal("https://custom-secret.test", options.BaseUrl);
        mockKeyVault.Verify(k => k.ObtenerSecretoAsync("MiSecreto--BaseUrl"), Times.Once);
    }
}
