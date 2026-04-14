using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Autenticacion.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Infraestructura.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ProveedorConfiguracionJwt"/>.
/// </summary>
public class ProveedorConfiguracionJwtPruebasUnitarias
{
    /// <summary>
    /// Si Key Vault falla y existe Jwt:SecretKey, debe usarse el fallback.
    /// </summary>
    [Fact]
    public async Task ObtenerSecretKeyAsync_KeyVaultFalla_DebeUsarConfiguracionLocal()
    {
        var keyVault = new Mock<IServicioKeyVault>();
        keyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("vault"));
        var configuracion = CrearConfiguracion(new Dictionary<string, string?>
        {
            ["Jwt:SecretKey"] = "clave-local-secreta"
        });
        var logger = new Mock<ILoggerPort>();
        var proveedor = new ProveedorConfiguracionJwt(keyVault.Object, configuracion, logger.Object);

        var secreto = await proveedor.ObtenerSecretKeyAsync();

        Assert.Equal("clave-local-secreta", secreto);
        logger.Verify(l => l.Error(It.Is<string>(m => m.Contains("SecretKey", StringComparison.Ordinal)), It.IsAny<Exception>()), Times.Once);
    }

    /// <summary>
    /// Segunda lectura del mismo valor debe usar caché en memoria sin llamar de nuevo a Key Vault.
    /// </summary>
    [Fact]
    public async Task ObtenerSecretKeyAsync_SegundaLlamada_NoDebeLlamarKeyVaultDeNuevo()
    {
        var keyVault = new Mock<IServicioKeyVault>();
        keyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync("desde-vault");
        var configuracion = CrearConfiguracion(new Dictionary<string, string?>());
        var proveedor = new ProveedorConfiguracionJwt(keyVault.Object, configuracion, new Mock<ILoggerPort>().Object);

        var primero = await proveedor.ObtenerSecretKeyAsync();
        var segundo = await proveedor.ObtenerSecretKeyAsync();

        Assert.Equal("desde-vault", primero);
        Assert.Equal("desde-vault", segundo);
        keyVault.Verify(k => k.ObtenerSecretoAsync(It.IsAny<string>()), Times.Once);
    }

    /// <summary>
    /// Minutos de access token con fallo de vault deben leerse de Jwt:AccessTokenExpirationMinutes.
    /// </summary>
    [Fact]
    public async Task ObtenerAccessTokenExpirationMinutesAsync_KeyVaultFalla_DebeUsarConfiguracionLocal()
    {
        var keyVault = new Mock<IServicioKeyVault>();
        keyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(new IOException("red"));
        var configuracion = CrearConfiguracion(new Dictionary<string, string?>
        {
            ["Jwt:AccessTokenExpirationMinutes"] = "33"
        });
        var logger = new Mock<ILoggerPort>();
        var proveedor = new ProveedorConfiguracionJwt(keyVault.Object, configuracion, logger.Object);

        var minutos = await proveedor.ObtenerAccessTokenExpirationMinutesAsync();

        Assert.Equal(33, minutos);
    }

    /// <summary>
    /// Refresh token minutes con fallback local.
    /// </summary>
    [Fact]
    public async Task ObtenerRefreshTokenExpirationMinutesAsync_KeyVaultFalla_DebeUsarConfiguracionLocal()
    {
        var keyVault = new Mock<IServicioKeyVault>();
        keyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(new Exception("kv"));
        var configuracion = CrearConfiguracion(new Dictionary<string, string?>
        {
            ["Jwt:RefreshTokenExpirationMinutes"] = "120"
        });
        var proveedor = new ProveedorConfiguracionJwt(keyVault.Object, configuracion, new Mock<ILoggerPort>().Object);

        Assert.Equal(120, await proveedor.ObtenerRefreshTokenExpirationMinutesAsync());
    }

    /// <summary>
    /// Session expiration minutes con fallback local.
    /// </summary>
    [Fact]
    public async Task ObtenerSessionExpirationMinutesAsync_KeyVaultFalla_DebeUsarConfiguracionLocal()
    {
        var keyVault = new Mock<IServicioKeyVault>();
        keyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(new Exception("kv"));
        var configuracion = CrearConfiguracion(new Dictionary<string, string?>
        {
            ["Jwt:SessionExpirationMinutes"] = "480"
        });
        var proveedor = new ProveedorConfiguracionJwt(keyVault.Object, configuracion, new Mock<ILoggerPort>().Object);

        Assert.Equal(480, await proveedor.ObtenerSessionExpirationMinutesAsync());
    }

    /// <summary>
    /// Issuer y audience con fallback tras error en vault.
    /// </summary>
    [Fact]
    public async Task ObtenerIssuerYAudience_KeyVaultFalla_DebeUsarConfiguracionLocal()
    {
        var keyVault = new Mock<IServicioKeyVault>();
        keyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(new Exception("kv"));
        var configuracion = CrearConfiguracion(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "https://issuer.test",
            ["Jwt:Audience"] = "api-audiencia"
        });
        var proveedor = new ProveedorConfiguracionJwt(keyVault.Object, configuracion, new Mock<ILoggerPort>().Object);

        Assert.Equal("https://issuer.test", await proveedor.ObtenerIssuerAsync());
        Assert.Equal("api-audiencia", await proveedor.ObtenerAudienceAsync());
    }

    private static IConfiguration CrearConfiguracion(Dictionary<string, string?> pares)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(pares!)
            .Build();
    }
}
