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
        var (key, _) = ObtenerTopicKey(services, configuration);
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
            var loggerEventGrid = sp.GetService<ILoggerPort>();
            return new EventGridBatchSenderHostedService(client, queue, loggerEventGrid, batchSizeInt, flushInt);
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
    /// No bloqueante: si Key Vault falla o no responde, se usa clave local o un valor de respaldo para que la aplicación arranque.
    /// </summary>
    private static (string key, bool desdeKeyVault) ObtenerTopicKey(IServiceCollection services, IConfiguration configuration)
    {
        var secretName = configuration[KeyVaultEventGridTopicKey];
        if (!string.IsNullOrWhiteSpace(secretName))
        {
            try
            {
                var (key, desdeKeyVault) = ObtenerTopicKeyDesdeKeyVault(services, configuration);
                if (!string.IsNullOrEmpty(key))
                    return (key, desdeKeyVault);
            }
            catch
            {
                // Key Vault falló o no respondió: no bloquear arranque, usar clave local o respaldo
            }
        }

        var keyLocal = configuration[LoggingEventGridTopicKey] ?? configuration[EventGridTopicKey];
        if (!string.IsNullOrEmpty(keyLocal))
            return (keyLocal, false);

        // Respaldo para que la app siempre arranque; los eventos a Event Grid pueden fallar hasta configurar la clave
        return ("EventGridKeyNoConfigurada-AppArrancaSinBloquear", false);
    }

    /// <summary>
    /// Obtiene la TopicKey desde KeyVault. Lanza si el secreto no existe o no se puede obtener.
    /// </summary>
    private static (string key, bool desdeKeyVault) ObtenerTopicKeyDesdeKeyVault(IServiceCollection services, IConfiguration configuration)
    {
        var serviceProvider = services.BuildServiceProvider();
        var keyVault = serviceProvider.GetRequiredService<IServicioKeyVault>();

        var secretName = configuration[KeyVaultEventGridTopicKey];
        if (string.IsNullOrWhiteSpace(secretName))
            throw new InvalidOperationException($"EventGrid TopicKey no configurado. Configure '{LoggingEventGridTopicKey}', '{EventGridTopicKey}' o '{KeyVaultEventGridTopicKey}'");

        var key = keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();
        if (!string.IsNullOrEmpty(key))
            return (key, true);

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
            var loggerEventGrid = sp.GetService<ILoggerPort>();
            return new EventGridAuditoriaAdapter(queue, servicioOrigen, loggerEventGrid, httpContextAccessor);
        });
    }
}

