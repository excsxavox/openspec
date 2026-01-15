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

        var endpoint = configuration["Logging:EventGrid:TopicEndpoint"] ?? configuration["EventGrid:TopicEndpoint"];

        if (string.IsNullOrEmpty(endpoint))
            throw new InvalidOperationException("EventGrid TopicEndpoint no configurado. Configure 'Logging:EventGrid:TopicEndpoint' o 'EventGrid:TopicEndpoint'");

        // Registrar un logger temporal para el bootstrap (antes de obtener KeyVault)
        // Este logger será reemplazado por el EventGridLoggerAdapter una vez configurado
        // Debe ser Singleton porque IServicioKeyVault (Singleton) lo consume
        services.AddSingleton<ILoggerPort>(sp =>
        {
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<BootstrapLoggerAdapter>>();
            return new BootstrapLoggerAdapter(logger);
        });

        // Obtener TopicKey desde KeyVault
        var serviceProvider = services.BuildServiceProvider();
        var keyVault = serviceProvider.GetRequiredService<IServicioKeyVault>();
        
        var secretName = configuration["KeyVault:EventGridTopicKey"];
        if (string.IsNullOrWhiteSpace(secretName))
            throw new InvalidOperationException("EventGrid TopicKey secret name no configurado. Configure 'KeyVault:EventGridTopicKey'");
        
        var key = keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();
        
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException($"EventGrid TopicKey no encontrado en KeyVault con el nombre '{secretName}'. Configure 'KeyVault:EventGridTopicKey' o asegúrese de que el secreto existe en KeyVault");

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

        var endpoint = configuration["EventGrid:TopicEndpoint"];

        if (string.IsNullOrEmpty(endpoint))
            throw new InvalidOperationException("EventGrid TopicEndpoint no configurado. Configure 'EventGrid:TopicEndpoint'");

        // Obtener TopicKey desde KeyVault
        string key;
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

        var keyVault = serviceProvider.GetRequiredService<IServicioKeyVault>();
        
        var secretName = configuration["KeyVault:EventGridTopicKey"];
        if (string.IsNullOrWhiteSpace(secretName))
            throw new InvalidOperationException("EventGrid TopicKey secret name no configurado. Configure 'KeyVault:EventGridTopicKey'");
        
        key = keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();
        
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException($"EventGrid TopicKey no encontrado en KeyVault con el nombre '{secretName}'. Configure 'KeyVault:EventGridTopicKey' o asegúrese de que el secreto existe en KeyVault");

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

