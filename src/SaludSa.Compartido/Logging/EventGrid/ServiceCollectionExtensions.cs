using Azure;
using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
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
    private const string LoggingEventGridBatchSize = "Logging:EventGrid:BatchSize";
    private const string LoggingEventGridFlushIntervalMs = "Logging:EventGrid:FlushIntervalMs";
    private const string ServiceBusAuditoriaConnectionString = "ServiceBus:Auditoria:ConnectionString";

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

        if (!string.IsNullOrWhiteSpace(configuration[ServiceBusAuditoriaConnectionString]))
        {
            services.AddSingleton<IEventGridEventQueue, ServiceBusEventGridEventQueue>();
        }
        else
        {
            RegistrarColaYWorkerEventGrid(services, configuration);
        }

        ReemplazarLoggerTemporal(services, servicioOrigen);

        return services;
    }

    /// <summary>
    /// Si está configurado ServiceBus:Auditoria:ConnectionString (Key Vault: ServiceBus--Auditoria--ConnectionString), registra la cola Service Bus (auditoria-eventos).
    /// Si no, registra cola en memoria + worker que envía por lotes a Event Grid.
    /// </summary>
    private static void RegistrarColaOWorkerSegunConfig(IServiceCollection services, IConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(configuration[ServiceBusAuditoriaConnectionString]))
        {
            services.AddSingleton<IEventGridEventQueue, ServiceBusEventGridEventQueue>();
            return;
        }
        RegistrarColaYWorkerEventGrid(services, configuration);
    }

    /// <summary>
    /// Registra la cola en memoria y el worker que envía por lotes a Event Grid (cuando no se usa Service Bus).
    /// </summary>
    private static void RegistrarColaYWorkerEventGrid(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<EventGridEventQueue>();
        services.AddSingleton<IEventGridEventQueue>(sp => sp.GetRequiredService<EventGridEventQueue>());

        var batchSize = configuration[LoggingEventGridBatchSize];
        var flushIntervalMs = configuration[LoggingEventGridFlushIntervalMs];
        var batchSizeInt = int.TryParse(batchSize, out var bs) ? bs : (int?)null;
        var flushInt = int.TryParse(flushIntervalMs, out var fm) ? fm : (int?)null;

        services.AddHostedService(sp =>
        {
            var client = sp.GetRequiredService<EventGridPublisherClient>();
            var queue = sp.GetRequiredService<EventGridEventQueue>();
            var logger = sp.GetService<ILogger<EventGridBatchSenderHostedService>>();
            return new EventGridBatchSenderHostedService(client, queue, logger, batchSizeInt, flushInt);
        });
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
            throw new InvalidOperationException(
                $"No se pudo obtener EventGrid TopicKey desde Key Vault (secreto '{secretName}'). Asegúrese de tener acceso a Key Vault. Error: {ex.Message}", ex);
        }

        throw new InvalidOperationException($"EventGrid TopicKey no encontrado en KeyVault con el nombre '{secretName}'.");
    }

    /// <summary>
    /// Crea el cliente de Event Grid Publisher
    /// </summary>
    private static EventGridPublisherClient CrearEventGridClient(string endpoint, string key)
    {
        return new EventGridPublisherClient(new Uri(endpoint), new AzureKeyCredential(key));
    }

    /// <summary>
    /// Reemplaza el logger temporal con el EventGridLoggerAdapter (encola a Event Grid por lotes).
    /// </summary>
    private static void ReemplazarLoggerTemporal(
        IServiceCollection services,
        string servicioOrigen)
    {
        var existingLoggerService = services.FirstOrDefault(s => s.ServiceType == typeof(ILoggerPort) && s.Lifetime == ServiceLifetime.Singleton);
        if (existingLoggerService != null)
        {
            services.Remove(existingLoggerService);
        }

        services.AddSingleton<ILoggerPort>(sp =>
        {
            var queue = sp.GetRequiredService<IEventGridEventQueue>();
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            return new EventGridLoggerAdapter(queue, servicioOrigen, httpContextAccessor);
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

        if (existingClient != null)
        {
            if (serviceProvider.GetService<IEventGridEventQueue>() == null)
                RegistrarColaOWorkerSegunConfig(services, configuration);
            RegistrarAuditoriaAdapter(services, existingClient, servicioOrigen);
            return services;
        }

        var endpoint = ObtenerEndpoint(configuration);
        var (key, _) = ObtenerTopicKey(services, configuration);
        var client = CrearEventGridClient(endpoint, key);
        services.AddSingleton(client);

        if (serviceProvider.GetService<IEventGridEventQueue>() == null)
            RegistrarColaOWorkerSegunConfig(services, configuration);
        RegistrarAuditoriaAdapter(services, client, servicioOrigen);

        return services;
    }

    /// <summary>
    /// Registra el adaptador de auditoría (encola a Event Grid por lotes).
    /// </summary>
    private static void RegistrarAuditoriaAdapter(
        IServiceCollection services,
        EventGridPublisherClient client,
        string servicioOrigen)
    {
        services.AddScoped<IAuditoriaPort>(sp =>
        {
            var queue = sp.GetRequiredService<IEventGridEventQueue>();
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<EventGridAuditoriaAdapter>>();
            return new EventGridAuditoriaAdapter(queue, servicioOrigen, logger, httpContextAccessor);
        });
    }
}

