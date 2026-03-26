using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Compartido.Infraestructura.Clientes;

/// <summary>
/// Extensiones para registrar las opciones de CustomerSupport desde Key Vault
/// </summary>
public static class CustomerSupportClienteExtensions
{
    /// <summary>
    /// Registra las opciones de CustomerSupport con configuración desde Key Vault
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarCustomerSupportCliente(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IConfigureOptions<CustomerSupportClienteOptions>>(sp =>
            new ConfigureCustomerSupportClienteOptions(
                sp.GetRequiredService<IServicioKeyVault>(),
                configuration,
                sp.GetRequiredService<ILoggerPort>()));

        services.Configure<CustomerSupportClienteOptions>(_ => { });
        return services;
    }
}

/// <summary>
/// Configurador de opciones de CustomerSupport desde Key Vault
/// </summary>
internal class ConfigureCustomerSupportClienteOptions : IConfigureOptions<CustomerSupportClienteOptions>
{
    private readonly IServicioKeyVault _keyVault;
    private readonly IConfiguration _configuration;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Crea el configurador de opciones de CustomerSupport.
    /// </summary>
    /// <param name="keyVault">Servicio de Key Vault para obtener secretos.</param>
    /// <param name="configuration">Configuración de la aplicación.</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones.</param>
    public ConfigureCustomerSupportClienteOptions(
        IServicioKeyVault keyVault,
        IConfiguration configuration,
        ILoggerPort loggerEventGrid)
    {
        _keyVault = keyVault ?? throw new ArgumentNullException(nameof(keyVault));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public void Configure(CustomerSupportClienteOptions options)
    {
        var baseUrlSecretName = _configuration["KeyVault:CustomerSupportBaseUrlSecret"] ?? "CustomerSupport--BaseUrl";

        string? baseUrl = null;
        try
        {
            baseUrl = _keyVault.ObtenerSecretoAsync(baseUrlSecretName).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Key Vault no disponible al obtener secreto de CustomerSupport; usando configuración directa", ex);
            baseUrl = _configuration["CustomerSupport:BaseUrl"];
        }

        if (string.IsNullOrEmpty(baseUrl))
        {
            baseUrl = _configuration["CustomerSupport:BaseUrl"];
        }
        // Una sola base: usar Affinity--BaseUrl (Key Vault) si CustomerSupport no tiene.
        if (string.IsNullOrEmpty(baseUrl))
        {
            try
            {
                var affinityBaseSecretName = _configuration["KeyVault:AffinityBaseUrlSecret"] ?? "Affinity--BaseUrl";
                baseUrl = _keyVault.ObtenerSecretoAsync(affinityBaseSecretName).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error("Key Vault no disponible al obtener secreto de Affinity para CustomerSupport; usando configuración directa", ex);
                baseUrl = _configuration["Affinity:BaseUrl"];
            }
        }

        options.BaseUrl = baseUrl ?? string.Empty;
    }
}
