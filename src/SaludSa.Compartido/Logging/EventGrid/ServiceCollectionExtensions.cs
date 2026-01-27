using Azure;
using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
        var key = ObtenerTopicKey(services, configuration);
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
    /// Obtiene la TopicKey desde configuración local o KeyVault
    /// </summary>
    private static string ObtenerTopicKey(IServiceCollection services, IConfiguration configuration)
    {
        var key = configuration[LoggingEventGridTopicKey] ?? configuration[EventGridTopicKey];

        if (string.IsNullOrEmpty(key))
        {
            key = ObtenerTopicKeyDesdeKeyVault(services, configuration);
        }

        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException($"EventGrid TopicKey no configurado. Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}'");

        return key;
    }

    /// <summary>
    /// Obtiene la TopicKey desde KeyVault con fallback a configuración local
    /// </summary>
    private static string ObtenerTopicKeyDesdeKeyVault(IServiceCollection services, IConfiguration configuration)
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
            {
                return key;
            }
        }
        catch (Exception ex) when (ex is Azure.RequestFailedException || ex.InnerException is System.Net.Sockets.SocketException)
        {
            return ObtenerFallbackKey(configuration, ex, secretName);
        }

        throw new InvalidOperationException($"EventGrid TopicKey no encontrado en KeyVault con el nombre '{secretName}'. Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}' en appsettings para desarrollo local");
    }

    /// <summary>
    /// Obtiene la key de fallback desde configuración local cuando KeyVault no está disponible
    /// </summary>
    private static string ObtenerFallbackKey(IConfiguration configuration, Exception ex, string secretName)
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
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<EventGridLoggerAdapter>>();
            return new EventGridLoggerAdapter(client, servicioOrigen, httpContextAccessor, logger);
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
        var key = ObtenerTopicKey(services, configuration);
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

