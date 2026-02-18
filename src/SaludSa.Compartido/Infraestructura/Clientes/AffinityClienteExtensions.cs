using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Compartido.Infraestructura.Clientes;

/// <summary>
/// Extensiones para registrar el cliente de Affinity siguiendo arquitectura hexagonal
/// </summary>
public static class AffinityClienteExtensions
{
    /// <summary>
    /// Registra el cliente de Affinity con configuración desde Key Vault
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarAffinityCliente(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Registrar HttpClient para el cliente Affinity
        services.AddHttpClient<IAffinityClientePort, AffinityClienteAdapter>();

        // Configurar opciones de Affinity desde Key Vault
        services.AddSingleton<IConfigureOptions<AffinityClienteOptions>>(sp =>
        {
            return new ConfigureAffinityClienteOptions(
                sp.GetRequiredService<IServicioKeyVault>(),
                configuration);
        });

        // Registrar opciones
        services.Configure<AffinityClienteOptions>(options => { });

        return services;
    }
}

/// <summary>
/// Configurador de opciones de Affinity desde Key Vault
/// </summary>
internal class ConfigureAffinityClienteOptions : IConfigureOptions<AffinityClienteOptions>
{
    private readonly IServicioKeyVault _keyVault;
    private readonly IConfiguration _configuration;

    public ConfigureAffinityClienteOptions(IServicioKeyVault keyVault, IConfiguration configuration)
    {
        _keyVault = keyVault ?? throw new ArgumentNullException(nameof(keyVault));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public void Configure(AffinityClienteOptions options)
    {
        // Leer los nombres de los secretos desde la configuración
        // Por defecto usa los nombres estándar si no están configurados
        var usernameSecretName = _configuration["KeyVault:AffinityUsernameSecret"] ?? "Affinity--Username";
        var passwordSecretName = _configuration["KeyVault:AffinityPasswordSecret"] ?? "Affinity--Password";
        var baseUrlSecretName = _configuration["KeyVault:AffinityBaseUrlSecret"] ?? "Affinity--BaseUrl";

        // Leer secretos directamente del Key Vault
        var usernameSecret = _keyVault.ObtenerSecretoAsync(usernameSecretName)
            .GetAwaiter().GetResult();
        var passwordSecret = _keyVault.ObtenerSecretoAsync(passwordSecretName)
            .GetAwaiter().GetResult();
        
        // BaseUrl puede venir del Key Vault o de la configuración directa
        string? baseUrlSecret = null;
        try
        {
            baseUrlSecret = _keyVault.ObtenerSecretoAsync(baseUrlSecretName)
                .GetAwaiter().GetResult();
        }
        catch
        {
            // Si falla, intentar leerlo de la configuración directa
            baseUrlSecret = _configuration["Affinity:BaseUrl"];
        }
        
        // Si BaseUrl no viene del Key Vault, intentar leerlo de la configuración directa
        if (string.IsNullOrEmpty(baseUrlSecret))
        {
            baseUrlSecret = _configuration["Affinity:BaseUrl"];
        }
        
        options.Username = usernameSecret ?? string.Empty;
        options.Password = passwordSecret ?? string.Empty;
        options.BaseUrl = baseUrlSecret ?? string.Empty;
    }
}
