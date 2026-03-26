using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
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
                configuration,
                sp.GetRequiredService<ILoggerPort>());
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
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el configurador de opciones de Affinity.
    /// </summary>
    /// <param name="keyVault">Servicio de Key Vault para obtener secretos.</param>
    /// <param name="configuration">Configuración de la aplicación.</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones.</param>
    public ConfigureAffinityClienteOptions(
        IServicioKeyVault keyVault,
        IConfiguration configuration,
        ILoggerPort loggerEventGrid)
    {
        _keyVault = keyVault ?? throw new ArgumentNullException(nameof(keyVault));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public void Configure(AffinityClienteOptions options)
    {
        // Leer los nombres de los secretos desde la configuración
        var usernameSecretName = _configuration["KeyVault:AffinityUsernameSecret"] ?? "Affinity--Username";
        var passwordSecretName = _configuration["KeyVault:AffinityPasswordSecret"] ?? "Affinity--Password";
        var baseUrlSecretName = _configuration["KeyVault:AffinityBaseUrlSecret"] ?? "Affinity--BaseUrl";

        // Intentar Key Vault; si falla (ej. desarrollo local sin Key Vault), usar configuración directa
        string? usernameSecret = ObtenerSecretoOConfig(usernameSecretName, "Affinity:Username");
        string? passwordSecret = ObtenerSecretoOConfig(passwordSecretName, "Affinity:Password");
        string? baseUrlSecret = ObtenerSecretoOConfig(baseUrlSecretName, "Affinity:BaseUrl");

        if (string.IsNullOrEmpty(baseUrlSecret))
        {
            baseUrlSecret = _configuration["Affinity:BaseUrl"];
        }

        options.Username = usernameSecret ?? string.Empty;
        options.Password = passwordSecret ?? string.Empty;
        // BaseUrl debe incluir /api (ej: https://host:7007/api). Las rutas no incluyen "api/" (ej: user/authenticate, sales/..., CustomerSupport/...).
        options.BaseUrl = baseUrlSecret ?? string.Empty;
    }

    private string? ObtenerSecretoOConfig(string nombreSecreto, string claveConfig)
    {
        try
        {
            return _keyVault.ObtenerSecretoAsync(nombreSecreto).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Key Vault no disponible al obtener secreto de Affinity; usando configuración directa", ex);
            return _configuration[claveConfig];
        }
    }
}
