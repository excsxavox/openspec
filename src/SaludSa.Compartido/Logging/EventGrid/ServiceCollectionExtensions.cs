using Azure;
using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.Compartido.Logging.KeyVault;
using System.Linq;

namespace SaludSa.Compartido.Infraestructura;

/// <summary>
/// Extension methods para configurar el sistema de logging con Event Grid.
/// </summary>
public static class ServiceCollectionExtensions
{
    private const string LoggingEventGridTopicKey = "Logging:EventGrid:TopicKey";
    private const string EventGridTopicKey = "EventGrid:TopicKey";
    private const string LoggingEventGridTopicEndpoint = "Logging:EventGrid:TopicEndpoint";
    private const string EventGridTopicEndpoint = "EventGrid:TopicEndpoint";
    private const string KeyVaultEventGridTopicKey = "KeyVault:EventGridTopicKey";

    /// <summary>
    /// Registra el sistema de logging con Event Grid.
    /// </summary>
    public static IServiceCollection AddEventGridLogging(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigen)
    {
        if (string.IsNullOrWhiteSpace(servicioOrigen))
            throw new ArgumentException("El nombre del servicio no puede estar vacío", nameof(servicioOrigen));

        services.AddHttpContextAccessor();

        var endpoint = ObtenerEndpoint(configuration);
        RegistrarLoggerTemporal(services);
        var (key, desdeKeyVault) = ObtenerTopicKey(services, configuration);
        LogTopicKeyEnUso(services, key, desdeKeyVault);
        var client = CrearEventGridClient(endpoint, key);
        
        services.AddSingleton(client);
        ReemplazarLoggerTemporal(services, client, servicioOrigen);

        return services;
    }

    /// <summary>
    /// Obtiene el endpoint de Event Grid desde la configuración
    /// </summary>
    private static string ObtenerEndpoint(IConfiguration configuration)
    {
        var endpoint = configuration[LoggingEventGridTopicEndpoint] ?? configuration[EventGridTopicEndpoint];

        if (string.IsNullOrEmpty(endpoint))
            throw new InvalidOperationException($"EventGrid TopicEndpoint no configurado. Configure '{LoggingEventGridTopicEndpoint}' o '{EventGridTopicEndpoint}'");

        return endpoint;
    }

    /// <summary>
    /// Registra un logger temporal para el bootstrap (antes de obtener KeyVault)
    /// </summary>
    private static void RegistrarLoggerTemporal(IServiceCollection services)
    {
        services.AddSingleton<ILoggerPort>(sp =>
        {
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<BootstrapLoggerAdapter>>();
            return new BootstrapLoggerAdapter(logger);
        });
    }

    /// <summary>
    /// Obtiene la TopicKey: prioriza Key Vault cuando KeyVault:EventGridTopicKey está configurado; si no, usa configuración local.
    /// </summary>
    private static (string key, bool desdeKeyVault) ObtenerTopicKey(IServiceCollection services, IConfiguration configuration)
    {
        var secretName = configuration[KeyVaultEventGridTopicKey];
        if (!string.IsNullOrWhiteSpace(secretName))
        {
            var (key, desdeKeyVault) = ObtenerTopicKeyDesdeKeyVault(services, configuration);
            if (!string.IsNullOrEmpty(key))
                return (key, desdeKeyVault);
        }

        var keyLocal = configuration[LoggingEventGridTopicKey] ?? configuration[EventGridTopicKey];
        if (string.IsNullOrEmpty(keyLocal))
            throw new InvalidOperationException($"EventGrid TopicKey no configurado. Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}' o '{KeyVaultEventGridTopicKey}' con nombre de secreto en Key Vault.");
        return (keyLocal, false);
    }

    /// <summary>
    /// Escribe en la salida la TopicKey en uso y su origen (Key Vault o config local) para comprobación en desarrollo. QUITAR en producción.
    /// </summary>
    private static void LogTopicKeyEnUso(IServiceCollection services, string key, bool desdeKeyVault)
    {
        var logger = services.BuildServiceProvider().GetService<ILoggerFactory>()
            ?.CreateLogger("SaludSa.Compartido.EventGrid");
        
        if (logger?.IsEnabled(LogLevel.Information) == true)
        {
            var origen = desdeKeyVault ? "Key Vault" : "configuración local";
            var valorKey = string.IsNullOrEmpty(key) ? "(vacía)" : key;
            logger.LogInformation(
                "EventGrid TopicKey en uso (solo desarrollo, quitar después) — origen: {Origen}, valor: {TopicKey}",
                origen,
                valorKey);
        }
    }

    /// <summary>
    /// Obtiene la TopicKey desde KeyVault con fallback a configuración local.
    /// </summary>
    private static (string key, bool desdeKeyVault) ObtenerTopicKeyDesdeKeyVault(IServiceCollection services, IConfiguration configuration)
    {
        var serviceProvider = services.BuildServiceProvider();
        var keyVault = serviceProvider.GetRequiredService<IServicioKeyVault>();

        var secretName = configuration[KeyVaultEventGridTopicKey];
        if (string.IsNullOrWhiteSpace(secretName))
            throw new InvalidOperationException($"EventGrid TopicKey no configurado. Configure '{LoggingEventGridTopicKey}', '{EventGridTopicKey}' o '{KeyVaultEventGridTopicKey}'");

        try
        {
            var key = keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();
            if (!string.IsNullOrEmpty(key))
                return (key, true);
        }
        catch (Exception ex) when (ex is Azure.RequestFailedException || ex.InnerException is System.Net.Sockets.SocketException)
        {
            return (ObtenerFallbackKey(configuration, ex), false);
        }

        throw new InvalidOperationException($"EventGrid TopicKey no encontrado en KeyVault con el nombre '{secretName}'. Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}' en appsettings para desarrollo local");
    }

    /// <summary>
    /// Obtiene la key de fallback desde configuración local cuando KeyVault no está disponible
    /// </summary>
    private static string ObtenerFallbackKey(IConfiguration configuration, Exception ex)
    {
        var fallbackKey = configuration[LoggingEventGridTopicKey] ?? configuration[EventGridTopicKey];
        
        if (string.IsNullOrEmpty(fallbackKey))
        {
            throw new InvalidOperationException(
                $"No se pudo obtener EventGrid TopicKey desde KeyVault y no hay configuración local disponible. " +
                $"Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}' en appsettings para desarrollo local. " +
                $"Error de KeyVault: {ex.Message}");
        }

        return fallbackKey;
    }

    /// <summary>
    /// Crea el cliente de Event Grid Publisher
    /// </summary>
    private static EventGridPublisherClient CrearEventGridClient(string endpoint, string key)
    {
        return new EventGridPublisherClient(new Uri(endpoint), new AzureKeyCredential(key));
    }

    /// <summary>
    /// Reemplaza el logger temporal con el EventGridLoggerAdapter
    /// </summary>
    private static void ReemplazarLoggerTemporal(
        IServiceCollection services,
        EventGridPublisherClient client,
        string servicioOrigen)
    {
        var existingLoggerService = services.FirstOrDefault(s => s.ServiceType == typeof(ILoggerPort) && s.Lifetime == ServiceLifetime.Singleton);
        if (existingLoggerService != null)
        {
            services.Remove(existingLoggerService);
        }

        services.AddSingleton<ILoggerPort>(sp =>
        {
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            return new EventGridLoggerAdapter(client, servicioOrigen, httpContextAccessor);
        });
    }

    /// <summary>
    /// Registra tanto el sistema de logging como auditoría con Event Grid.
    /// Este es el método principal que deben usar los microservicios.
    /// </summary>
    public static IServiceCollection AgregarLoggingEventGrid(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigen)
    {
        services.AddEventGridLogging(configuration, servicioOrigen);
        services.AddEventGridAuditoria(configuration, servicioOrigen);
        return services;
    }

    /// <summary>
    /// Registra el sistema de auditoría con Event Grid.
    /// </summary>
    public static IServiceCollection AddEventGridAuditoria(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigen)
    {
        if (string.IsNullOrWhiteSpace(servicioOrigen))
            throw new ArgumentException("El nombre del servicio no puede estar vacío", nameof(servicioOrigen));

        services.AddHttpContextAccessor();

        var serviceProvider = services.BuildServiceProvider();
        var existingClient = serviceProvider.GetService<EventGridPublisherClient>();
        
        // Si ya existe un cliente, reutilizarlo (no necesitamos obtener la key de nuevo)
        if (existingClient != null)
        {
            RegistrarAuditoriaAdapter(services, existingClient, servicioOrigen);
            return services;
        }

        // Si no existe cliente, crear uno nuevo reutilizando la lógica existente
        var endpoint = ObtenerEndpoint(configuration);
        var (key, _) = ObtenerTopicKey(services, configuration);
        var client = CrearEventGridClient(endpoint, key);
        services.AddSingleton(client);

        RegistrarAuditoriaAdapter(services, client, servicioOrigen);

        return services;
    }

    /// <summary>
    /// Registra el adaptador de auditoría con Event Grid
    /// </summary>
    private static void RegistrarAuditoriaAdapter(
        IServiceCollection services,
        EventGridPublisherClient client,
        string servicioOrigen)
    {
        services.AddScoped<IAuditoriaPort>(sp =>
        {
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<EventGridAuditoriaAdapter>>();
            return new EventGridAuditoriaAdapter(client, servicioOrigen, logger, httpContextAccessor);
        });
    }
}

