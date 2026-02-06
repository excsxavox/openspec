using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Catalogos.Api.Configuracion;

/// <summary>
/// Configurador de credenciales de Affinity desde Key Vault
/// Lee los secretos directamente usando IServicioKeyVault (igual que otros microservicios)
/// Los nombres de los secretos se leen desde la configuración (appsettings.json)
/// </summary>
public class ConfigureAffinityCredencialesOptions : IConfigureOptions<AffinityCredencialesOptions>
{
    private readonly IServicioKeyVault _keyVault;
    private readonly IConfiguration _configuration;

    public ConfigureAffinityCredencialesOptions(IServicioKeyVault keyVault, IConfiguration configuration)
    {
        _keyVault = keyVault ?? throw new ArgumentNullException(nameof(keyVault));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public void Configure(AffinityCredencialesOptions options)
    {
        // Leer los nombres de los secretos desde la configuración
        var usernameSecretName = _configuration["KeyVault:AffinityUsernameSecret"] 
            ?? throw new InvalidOperationException("KeyVault:AffinityUsernameSecret no está configurado en appsettings.json");
        var passwordSecretName = _configuration["KeyVault:AffinityPasswordSecret"] 
            ?? throw new InvalidOperationException("KeyVault:AffinityPasswordSecret no está configurado en appsettings.json");
        var baseUrlSecretName = _configuration["KeyVault:AffinityBaseUrlSecret"];
        
        // Leer secretos directamente del Key Vault usando los nombres de secretos desde configuración
        var usernameSecret = _keyVault.ObtenerSecretoAsync(usernameSecretName)
            .GetAwaiter().GetResult();
        var passwordSecret = _keyVault.ObtenerSecretoAsync(passwordSecretName)
            .GetAwaiter().GetResult();
        
        // BaseUrl puede venir del Key Vault o de la configuración directa
        string? baseUrlSecret = null;
        if (!string.IsNullOrEmpty(baseUrlSecretName))
        {
            baseUrlSecret = _keyVault.ObtenerSecretoAsync(baseUrlSecretName)
                .GetAwaiter().GetResult();
        }
        
        // Si BaseUrl no viene del Key Vault, intentar leerlo de la configuración directa
        if (string.IsNullOrEmpty(baseUrlSecret))
        {
            baseUrlSecret = _configuration["Affinity:BaseUrl"];
        }
        
        options.Username = usernameSecret ?? "";
        options.Password = passwordSecret ?? "";
        options.BaseUrl = baseUrlSecret ?? "";
    }
}
