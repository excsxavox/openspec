using Azure;
using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;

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
        var key = configuration["Logging:EventGrid:TopicKey"] ?? configuration["EventGrid:TopicKey"];

        if (string.IsNullOrEmpty(endpoint))
            throw new InvalidOperationException("EventGrid TopicEndpoint no configurado. Configure 'Logging:EventGrid:TopicEndpoint' o 'EventGrid:TopicEndpoint'");
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException("EventGrid TopicKey no configurado. Configure 'Logging:EventGrid:TopicKey' o 'EventGrid:TopicKey'");

        var client = new EventGridPublisherClient(new Uri(endpoint), new AzureKeyCredential(key));
        services.AddSingleton(client);

        services.AddScoped<ILoggerPort>(sp =>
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
        // Intentar obtener el key de múltiples fuentes, con fallback
        var key = configuration["Logging:EventGrid:TopicKey"] 
               ?? configuration["EventGrid:TopicKey"];

        if (string.IsNullOrEmpty(endpoint))
            throw new InvalidOperationException("EventGrid TopicEndpoint no configurado. Configure 'EventGrid:TopicEndpoint'");
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException("EventGrid TopicKey no configurado. Configure 'Logging:EventGrid:TopicKey' o 'EventGrid:TopicKey'");

        var existingClient = services.BuildServiceProvider().GetService<EventGridPublisherClient>();
        var client = existingClient ?? new EventGridPublisherClient(new Uri(endpoint), new AzureKeyCredential(key));
        
        if (existingClient == null)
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

