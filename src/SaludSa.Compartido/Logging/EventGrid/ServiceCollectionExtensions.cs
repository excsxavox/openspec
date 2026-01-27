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

        var endpoint = configuration[LoggingEventGridTopicEndpoint] ?? configuration[EventGridTopicEndpoint];

        if (string.IsNullOrEmpty(endpoint))
            throw new InvalidOperationException($"EventGrid TopicEndpoint no configurado. Configure '{LoggingEventGridTopicEndpoint}' o '{EventGridTopicEndpoint}'");

        // Registrar un logger temporal para el bootstrap (antes de obtener KeyVault)
        // Este logger será reemplazado por el EventGridLoggerAdapter una vez configurado
        // Debe ser Singleton porque IServicioKeyVault (Singleton) lo consume
        services.AddSingleton<ILoggerPort>(sp =>
        {
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<BootstrapLoggerAdapter>>();
            return new BootstrapLoggerAdapter(logger);
        });

        // Obtener TopicKey: primero desde configuración local, luego desde KeyVault
        string? key = configuration[LoggingEventGridTopicKey] ?? configuration[EventGridTopicKey];
        
        if (string.IsNullOrEmpty(key))
        {
            // Si no está en configuración local, intentar obtenerlo desde KeyVault
            var serviceProvider = services.BuildServiceProvider();
            var keyVault = serviceProvider.GetRequiredService<IServicioKeyVault>();
            
            var secretName = configuration[KeyVaultEventGridTopicKey];
            if (string.IsNullOrWhiteSpace(secretName))
                throw new InvalidOperationException($"EventGrid TopicKey no configurado. Configure '{LoggingEventGridTopicKey}', '{EventGridTopicKey}' o '{KeyVaultEventGridTopicKey}'");
            
            try
            {
                key = keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();
            }
            catch (Exception ex) when (ex is Azure.RequestFailedException || ex.InnerException is System.Net.Sockets.SocketException)
            {
                // En desarrollo local, si KeyVault no está disponible, usar configuración local o fallback
                var fallbackKey = configuration[LoggingEventGridTopicKey] ?? configuration[EventGridTopicKey];
                if (string.IsNullOrEmpty(fallbackKey))
                {
                    throw new InvalidOperationException(
                        $"No se pudo obtener EventGrid TopicKey desde KeyVault y no hay configuración local disponible. " +
                        $"Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}' en appsettings para desarrollo local. " +
                        $"Error de KeyVault: {ex.Message}");
                }
                key = fallbackKey;
            }
            
            if (string.IsNullOrEmpty(key))
                throw new InvalidOperationException($"EventGrid TopicKey no encontrado en KeyVault con el nombre '{secretName}'. Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}' en appsettings para desarrollo local");
        }

        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException($"EventGrid TopicKey no configurado. Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}'");

        var client = new EventGridPublisherClient(new Uri(endpoint), new AzureKeyCredential(key));
        services.AddSingleton(client);

        // Reemplazar el logger temporal con el EventGridLoggerAdapter
        // Debe ser Singleton porque IServicioKeyVault (Singleton) lo consume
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

        return services;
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

        var endpoint = configuration[EventGridTopicEndpoint];

        if (string.IsNullOrEmpty(endpoint))
            throw new InvalidOperationException($"EventGrid TopicEndpoint no configurado. Configure '{EventGridTopicEndpoint}'");

        // Obtener TopicKey: primero desde configuración local, luego desde KeyVault
        string? key = configuration[LoggingEventGridTopicKey] ?? configuration[EventGridTopicKey];
        
        var serviceProvider = services.BuildServiceProvider();
        var existingClient = serviceProvider.GetService<EventGridPublisherClient>();
        
        // Si ya existe un cliente, reutilizarlo (no necesitamos obtener la key de nuevo)
        if (existingClient != null)
        {
            services.AddScoped<IAuditoriaPort>(sp =>
            {
                var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
                var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<EventGridAuditoriaAdapter>>();
                return new EventGridAuditoriaAdapter(existingClient, servicioOrigen, logger, httpContextAccessor);
            });
            return services;
        }

        if (string.IsNullOrEmpty(key))
        {
            // Si no está en configuración local, intentar obtenerlo desde KeyVault
            var keyVault = serviceProvider.GetRequiredService<IServicioKeyVault>();
            
            var secretName = configuration[KeyVaultEventGridTopicKey];
            if (string.IsNullOrWhiteSpace(secretName))
                throw new InvalidOperationException($"EventGrid TopicKey no configurado. Configure '{LoggingEventGridTopicKey}', '{EventGridTopicKey}' o '{KeyVaultEventGridTopicKey}'");
            
            try
            {
                key = keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();
            }
            catch (Exception ex) when (ex is Azure.RequestFailedException || ex.InnerException is System.Net.Sockets.SocketException)
            {
                // En desarrollo local, si KeyVault no está disponible, usar configuración local o fallback
                var fallbackKey = configuration[LoggingEventGridTopicKey] ?? configuration[EventGridTopicKey];
                if (string.IsNullOrEmpty(fallbackKey))
                {
                    throw new InvalidOperationException(
                        $"No se pudo obtener EventGrid TopicKey desde KeyVault y no hay configuración local disponible. " +
                        $"Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}' en appsettings para desarrollo local. " +
                        $"Error de KeyVault: {ex.Message}");
                }
                key = fallbackKey;
            }
            
            if (string.IsNullOrEmpty(key))
                throw new InvalidOperationException($"EventGrid TopicKey no encontrado en KeyVault con el nombre '{secretName}'. Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}' en appsettings para desarrollo local");
        }

        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException($"EventGrid TopicKey no configurado. Configure '{LoggingEventGridTopicKey}' o '{EventGridTopicKey}'");

        var client = new EventGridPublisherClient(new Uri(endpoint), new AzureKeyCredential(key));
        services.AddSingleton(client);

        services.AddScoped<IAuditoriaPort>(sp =>
        {
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<EventGridAuditoriaAdapter>>();
            return new EventGridAuditoriaAdapter(client, servicioOrigen, logger, httpContextAccessor);
        });

        return services;
    }
}

