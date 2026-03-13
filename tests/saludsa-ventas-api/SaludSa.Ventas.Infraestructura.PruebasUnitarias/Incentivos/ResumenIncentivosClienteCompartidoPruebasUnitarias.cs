using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Infraestructura.Incentivos;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Incentivos;

/// <summary>
/// Pruebas unitarias para <see cref="ResumenIncentivosClienteCompartido"/> (resolución de URL base y opciones JSON).
/// </summary>
public class ResumenIncentivosClienteCompartidoPruebasUnitarias
{
    [Fact]
    public void ResolverBaseUrl_ConBaseUrlEnOpciones_DeberiaDevolverEsaUrl()
    {
        var opts = new ResumenIncentivosFunctionOpciones { BaseUrl = "https://api.ejemplo.com" };
        var config = new ConfigurationBuilder().Build();
        var keyVault = new Mock<IServicioKeyVault>();

        var resultado = ResumenIncentivosClienteCompartido.ResolverBaseUrl(opts, config, keyVault.Object);

        Assert.Equal("https://api.ejemplo.com", resultado);
        keyVault.Invocations.Clear();
    }

    [Fact]
    public void ResolverBaseUrl_SinBaseUrlEnOpcionesPeroConConfig_DeberiaDevolverUrlDeConfig()
    {
        var opts = new ResumenIncentivosFunctionOpciones { BaseUrl = "" };
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [ResumenIncentivosFunctionOpciones.FunctionsBaseUrlConfigKey] = "https://function.config.com"
            })
            .Build();
        var keyVault = new Mock<IServicioKeyVault>();

        var resultado = ResumenIncentivosClienteCompartido.ResolverBaseUrl(opts, config, keyVault.Object);

        Assert.Equal("https://function.config.com", resultado);
    }

    [Fact]
    public void ResolverBaseUrl_SinOpcionesNiConfigPeroConKeyVault_DeberiaDevolverUrlDelSecreto()
    {
        var opts = new ResumenIncentivosFunctionOpciones { BaseUrl = "" };
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c[ResumenIncentivosFunctionOpciones.FunctionsBaseUrlConfigKey]).Returns((string?)null);
        mockConfig.Setup(c => c[ResumenIncentivosFunctionOpciones.KeyVaultBaseUrlSecretConfigKey]).Returns("secreto-url");
        var keyVault = new Mock<IServicioKeyVault>();
        keyVault.Setup(k => k.ObtenerSecretoONuloAsync("secreto-url")).ReturnsAsync("https://keyvault.ejemplo.com");

        var resultado = ResumenIncentivosClienteCompartido.ResolverBaseUrl(opts, mockConfig.Object, keyVault.Object);

        Assert.Equal("https://keyvault.ejemplo.com", resultado);
    }

    [Fact]
    public void ResolverBaseUrl_SinNingunaUrlConfigurada_DeberiaLanzarInvalidOperationExceptionConMensajeCompartido()
    {
        var opts = new ResumenIncentivosFunctionOpciones { BaseUrl = "" };
        var config = new ConfigurationBuilder().Build();
        var keyVault = new Mock<IServicioKeyVault>();
        keyVault.Setup(k => k.ObtenerSecretoONuloAsync(It.IsAny<string>())).ReturnsAsync((string?)null);

        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c[ResumenIncentivosFunctionOpciones.FunctionsBaseUrlConfigKey]).Returns((string?)null);
        mockConfig.Setup(c => c[ResumenIncentivosFunctionOpciones.KeyVaultBaseUrlSecretConfigKey]).Returns((string?)null);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            ResumenIncentivosClienteCompartido.ResolverBaseUrl(opts, mockConfig.Object, keyVault.Object));

        Assert.Equal(ResumenIncentivosClienteCompartido.MensajeUrlBaseNoConfigurada, ex.Message);
    }

    [Fact]
    public void ResolverBaseUrl_ConSecretoKeyVaultQueNoEsUriValida_DeberiaLanzarInvalidOperationException()
    {
        var opts = new ResumenIncentivosFunctionOpciones { BaseUrl = "" };
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c[ResumenIncentivosFunctionOpciones.FunctionsBaseUrlConfigKey]).Returns((string?)null);
        mockConfig.Setup(c => c[ResumenIncentivosFunctionOpciones.KeyVaultBaseUrlSecretConfigKey]).Returns("mi-secreto");
        var keyVault = new Mock<IServicioKeyVault>();
        keyVault.Setup(k => k.ObtenerSecretoONuloAsync("mi-secreto")).ReturnsAsync("no-es-una-url-valida");

        var ex = Assert.Throws<InvalidOperationException>(() =>
            ResumenIncentivosClienteCompartido.ResolverBaseUrl(opts, mockConfig.Object, keyVault.Object));

        Assert.Contains("mi-secreto", ex.Message);
        Assert.Contains("URL absoluta", ex.Message);
    }

    [Fact]
    public void OpcionesJson_NoDebeSerNulo()
    {
        Assert.NotNull(ResumenIncentivosClienteCompartido.OpcionesJson);
    }

    [Fact]
    public void MensajeUrlBaseNoConfigurada_NoDebeEstarVacio()
    {
        Assert.False(string.IsNullOrWhiteSpace(ResumenIncentivosClienteCompartido.MensajeUrlBaseNoConfigurada));
    }
}
