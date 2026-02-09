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
    private const string LoggingEventGridBatchSize = "Logging:EventGrid:BatchSize";
    private const string LoggingEventGridFlushIntervalMs = "Logging:EventGrid:FlushIntervalMs";
    private const string ServiceBusAuditoriaConnectionString = "ServiceBus:Auditoria:ConnectionString";

    /// <summary>
    /// Registra el sistema de logging. Si Event Grid está configurado, encola a Event Grid/Service Bus de forma no bloqueante (sin resolver cola ni Key Vault en el arranque).
    /// Si no, registra ILoggerPort no-op para que los micros arranquen.
    /// </summary>
    public static IServiceCollection AddEventGridLogging(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigen)
    {
        if (string.IsNullOrWhiteSpace(servicioOrigen))
            throw new ArgumentException("El nombre del servicio no puede estar vacío", nameof(servicioOrigen));

        services.AddHttpContextAccessor();

        var endpoint = TryObtenerEndpoint(configuration);
        if (string.IsNullOrEmpty(endpoint))
        {
            services.AddSingleton<ILoggerPort, NoOpLoggerPort>();
            return services;
        }

        // No bloqueante: solo registro; la cola y el client se resuelven en el primer uso
        var key = ObtenerTopicKeySoloConfig(configuration);
        services.AddSingleton(_ => CrearEventGridClient(ObtenerEndpoint(configuration), key));
        RegistrarColaOWorkerSegunConfig(services, configuration);
        ReemplazarLoggerTemporal(services, servicioOrigen);
        return services;
    }

    /// <summary>
    /// Siempre registra cola en memoria + worker a Event Grid (directo). Si además está configurado Service Bus, IEventGridEventQueue intenta bus primero y si falla va directo a Event Grid.
    /// </summary>
    private static void RegistrarColaOWorkerSegunConfig(IServiceCollection services, IConfiguration configuration)
    {
        RegistrarColaYWorkerEventGrid(services, configuration);

        if (!string.IsNullOrWhiteSpace(configuration[ServiceBusAuditoriaConnectionString]))
        {
            services.AddSingleton<ServiceBusEventGridEventQueue>(sp => new ServiceBusEventGridEventQueue(sp.GetRequiredService<IConfiguration>(), loggerEventGrid: null));
            services.AddSingleton<IEventGridEventQueue>(sp => new ServiceBusConFallbackEventGridQueue(
                sp.GetRequiredService<ServiceBusEventGridEventQueue>(),
                sp.GetRequiredService<EventGridEventQueue>()));
        }
        else
        {
            services.AddSingleton<IEventGridEventQueue>(sp => sp.GetRequiredService<EventGridEventQueue>());
        }
    }

    /// <summary>
    /// Registra la cola en memoria y el worker que envía por lotes a Event Grid (siempre; sirve como camino directo y como fallback del bus).
    /// No registra IEventGridEventQueue; lo hace RegistrarColaOWorkerSegunConfig.
    /// </summary>
    private static void RegistrarColaYWorkerEventGrid(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<EventGridEventQueue>();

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
    /// Obtiene el endpoint de Event Grid desde la configuración, o null si no está configurado (no bloquea arranque).
    /// </summary>
    private static string? TryObtenerEndpoint(IConfiguration configuration)
    {
        var endpoint = configuration[LoggingEventGridTopicEndpoint] ?? configuration[EventGridTopicEndpoint];
        return string.IsNullOrEmpty(endpoint) ? null : endpoint;
    }

    /// <summary>
    /// Obtiene el endpoint de Event Grid desde la configuración
    /// </summary>
    private static string ObtenerEndpoint(IConfiguration configuration)
    {
        var endpoint = TryObtenerEndpoint(configuration);
        if (string.IsNullOrEmpty(endpoint))
            throw new InvalidOperationException($"EventGrid TopicEndpoint no configurado. Configure '{LoggingEventGridTopicEndpoint}' o '{EventGridTopicEndpoint}'");
        return endpoint;
    }

    /// <summary>
    /// Obtiene la TopicKey desde configuración local. No bloqueante: nunca llama a Key Vault en el arranque.
    /// Use clave en appsettings (Logging:EventGrid:TopicKey o EventGrid:TopicKey) o respaldo para que la app arranque.
    /// </summary>
    private static string ObtenerTopicKeySoloConfig(IConfiguration configuration)
    {
        var keyLocal = configuration[LoggingEventGridTopicKey] ?? configuration[EventGridTopicKey];
        if (!string.IsNullOrEmpty(keyLocal))
            return keyLocal;

        // Respaldo para que la app siempre arranque; los eventos a Event Grid pueden fallar hasta configurar la clave
        return "EventGridKeyNoConfigurada-AppArrancaSinBloquear";
    }

    /// <summary>
    /// Crea el cliente de Event Grid Publisher
    /// </summary>
    private static EventGridPublisherClient CrearEventGridClient(string endpoint, string key)
    {
        return new EventGridPublisherClient(new Uri(endpoint), new AzureKeyCredential(key));
    }

    /// <summary>
    /// Registra el EventGridLoggerAdapter (encola a Event Grid por lotes). La cola se resuelve en el primer uso.
    /// </summary>
    private static void ReemplazarLoggerTemporal(
        IServiceCollection services,
        string servicioOrigen)
    {
        var existingLoggerService = services.FirstOrDefault(s => s.ServiceType == typeof(ILoggerPort) && s.Lifetime == ServiceLifetime.Singleton);
        if (existingLoggerService != null)
            services.Remove(existingLoggerService);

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
    /// Registra el sistema de auditoría. Si Event Grid está configurado, encola de forma no bloqueante (cola resuelta en el primer uso).
    /// Si no, registra IAuditoriaPort no-op para que los micros arranquen.
    /// </summary>
    public static IServiceCollection AddEventGridAuditoria(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigen)
    {
        if (string.IsNullOrWhiteSpace(servicioOrigen))
            throw new ArgumentException("El nombre del servicio no puede estar vacío", nameof(servicioOrigen));

        services.AddHttpContextAccessor();

        if (string.IsNullOrEmpty(TryObtenerEndpoint(configuration)))
        {
            services.AddScoped<IAuditoriaPort, NoOpAuditoriaPort>();
            return services;
        }

        RegistrarAuditoriaAdapter(services, servicioOrigen);
        return services;
    }

    /// <summary>
    /// Registra el adaptador de auditoría (encola a Event Grid por lotes). La cola se resuelve en el primer uso.
    /// </summary>
    private static void RegistrarAuditoriaAdapter(IServiceCollection services, string servicioOrigen)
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

