using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioInternalEntraId"/>.
/// </summary>
public class ServicioInternalEntraIdPruebasUnitarias
{
    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioInternalEntraId(null!, mockKeyVault.Object, mockLogger.Object));

        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioKeyVaultNull_DeberiaLanzarArgumentNullException()
    {
        var config = new ConfigurationBuilder().Build();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioInternalEntraId(config, null!, mockLogger.Object));

        Assert.Equal("servicioKeyVault", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var config = new ConfigurationBuilder().Build();
        var mockKeyVault = new Mock<IServicioKeyVault>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioInternalEntraId(config, mockKeyVault.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_NoDeberiaLanzar()
    {
        var config = new ConfigurationBuilder().Build();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var servicio = new ServicioInternalEntraId(config, mockKeyVault.Object, mockLogger.Object);

        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task UsuarioExisteAsync_ConfigIncompletaSinNombresSecretos_DeberiaLanzarInvalidOperationException()
    {
        var config = new ConfigurationBuilder().Build(); // Sin OAuth:Interno:KeyVaultSecrets
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var servicio = new ServicioInternalEntraId(config, mockKeyVault.Object, mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.UsuarioExisteAsync("test@test.com", CancellationToken.None));

        Assert.Contains("OAuth Interno incompleta", ex.Message);
    }

    [Fact]
    public async Task UsuarioExisteAsync_KeyVaultLanzaAlObtenerSecretos_DeberiaLanzarErrorOperacionException()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OAuth:Interno:KeyVaultSecrets:TenantId"] = "tenant-secret",
                ["OAuth:Interno:KeyVaultSecrets:ClientId"] = "client-secret",
                ["OAuth:Interno:KeyVaultSecrets:ClientSecret"] = "secret-name"
            })
            .Build();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("KeyVault no disponible"));
        var mockLogger = new Mock<ILoggerPort>();

        var servicio = new ServicioInternalEntraId(config, mockKeyVault.Object, mockLogger.Object);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            servicio.UsuarioExisteAsync("test@test.com", CancellationToken.None));

        Assert.Contains("Error al verificar existencia del usuario en Entra ID interno", ex.Message);
        Assert.NotNull(ex.InnerException);
    }
}
