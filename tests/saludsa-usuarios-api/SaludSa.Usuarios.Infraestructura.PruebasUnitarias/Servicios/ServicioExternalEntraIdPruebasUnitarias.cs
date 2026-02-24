using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioExternalEntraId"/>.
/// </summary>
public class ServicioExternalEntraIdPruebasUnitarias
{
    [Fact]
    public void Constructor_ConParametrosValidos_NoDeberiaLanzar()
    {
        var config = new ConfigurationBuilder().Build();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var servicio = new ServicioExternalEntraId(config, mockKeyVault.Object, mockLogger.Object);

        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task UsuarioExisteAsync_ConfigIncompletaSinNombresSecretos_DeberiaRetornarFalse()
    {
        var config = new ConfigurationBuilder().Build();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var servicio = new ServicioExternalEntraId(config, mockKeyVault.Object, mockLogger.Object);

        var resultado = await servicio.UsuarioExisteAsync("test@test.com", CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task UsuarioExisteAsync_KeyVaultLanza_DeberiaRetornarFalse()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OAuth:Externo:KeyVaultSecrets:TenantId"] = "tenant-secret",
                ["OAuth:Externo:KeyVaultSecrets:ClientId"] = "client-secret",
                ["OAuth:Externo:KeyVaultSecrets:ClientSecret"] = "secret-name"
            })
            .Build();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("KeyVault no disponible"));
        var mockLogger = new Mock<ILoggerPort>();

        var servicio = new ServicioExternalEntraId(config, mockKeyVault.Object, mockLogger.Object);

        var resultado = await servicio.UsuarioExisteAsync("test@test.com", CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task CrearInvitacionAsync_KeyVaultLanza_DeberiaRetornarNull()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OAuth:Externo:KeyVaultSecrets:TenantId"] = "tenant-secret",
                ["OAuth:Externo:KeyVaultSecrets:ClientId"] = "client-secret",
                ["OAuth:Externo:KeyVaultSecrets:ClientSecret"] = "secret-name"
            })
            .Build();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault
            .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("KeyVault no disponible"));
        var mockLogger = new Mock<ILoggerPort>();

        var servicio = new ServicioExternalEntraId(config, mockKeyVault.Object, mockLogger.Object);

        var resultado = await servicio.CrearInvitacionAsync("test@test.com", "Nombre Completo", CancellationToken.None);

        Assert.Null(resultado);
    }
}
