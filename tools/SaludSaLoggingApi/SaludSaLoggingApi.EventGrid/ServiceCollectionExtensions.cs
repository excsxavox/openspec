using Azure;
using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SaludSa.LoggingApi.Abstractions;

namespace SaludSa.LoggingApi.EventGrid;

/// <summary>
/// Extension methods para simplificar la configuración del sistema de logging con Event Grid.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registra el sistema de logging con Event Grid usando configuración desde IConfiguration.
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="servicioOrigen">Nombre del servicio que genera los logs (ej: "MyApp", "PaymentService")</param>
    /// <returns>IServiceCollection para encadenar llamadas</returns>
    public static IServiceCollection AddEventGridLogging(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigen)
    {
        if (services == null)
            throw new ArgumentNullException(nameof(services));
        if (configuration == null)
            throw new ArgumentNullException(nameof(configuration));
        if (string.IsNullOrWhiteSpace(servicioOrigen))
            throw new ArgumentException("El nombre del servicio no puede estar vacío", nameof(servicioOrigen));

        // 1. Registrar HttpContextAccessor (necesario para correlacionId, usuario, IP)
        services.AddHttpContextAccessor();

        // 2. Obtener configuración de Event Grid para logging
        var logEventGridEndpoint = configuration["Logging:EventGrid:TopicEndpoint"];
        var logEventGridKey = configuration["Logging:EventGrid:TopicKey"];

        // 3. Si no está configurado, intentar usar el de auditoría como fallback
        if (string.IsNullOrEmpty(logEventGridEndpoint))
        {
            logEventGridEndpoint = configuration["EventGrid:TopicEndpoint"];
            logEventGridKey = configuration["EventGrid:TopicKey"];
        }

        // 4. Validar configuración
        if (string.IsNullOrEmpty(logEventGridEndpoint))
        {
            throw new InvalidOperationException(
                "EventGrid TopicEndpoint no configurado. " +
                "Configure 'Logging:EventGrid:TopicEndpoint' o 'EventGrid:TopicEndpoint' en appsettings.json");
        }

        if (string.IsNullOrEmpty(logEventGridKey))
        {
            throw new InvalidOperationException(
                "EventGrid TopicKey no configurado. " +
                "Configure 'Logging:EventGrid:TopicKey' o 'EventGrid:TopicKey' en appsettings.json");
        }

        // 5. Crear EventGridPublisherClient
        var logEventGridClient = new EventGridPublisherClient(
            new Uri(logEventGridEndpoint),
            new AzureKeyCredential(logEventGridKey));

        services.AddSingleton(logEventGridClient);

        // 6. Registrar ILoggerPort
        services.AddScoped<ILoggerPort>(sp =>
        {
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<EventGridLoggerAdapter>>();
            return new EventGridLoggerAdapter(
                logEventGridClient,
                servicioOrigen,
                httpContextAccessor,
                logger);
        });

        return services;
    }

    /// <summary>
    /// Registra el sistema de logging con Event Grid usando un cliente existente.
    /// Útil cuando ya tienes un EventGridPublisherClient configurado y quieres reutilizarlo.
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="eventGridClient">Cliente de Event Grid ya configurado</param>
    /// <param name="servicioOrigen">Nombre del servicio que genera los logs</param>
    /// <returns>IServiceCollection para encadenar llamadas</returns>
    public static IServiceCollection AddEventGridLogging(
        this IServiceCollection services,
        EventGridPublisherClient eventGridClient,
        string servicioOrigen)
    {
        if (services == null)
            throw new ArgumentNullException(nameof(services));
        if (eventGridClient == null)
            throw new ArgumentNullException(nameof(eventGridClient));
        if (string.IsNullOrWhiteSpace(servicioOrigen))
            throw new ArgumentException("El nombre del servicio no puede estar vacío", nameof(servicioOrigen));

        // Registrar HttpContextAccessor
        services.AddHttpContextAccessor();

        // Registrar ILoggerPort
        services.AddScoped<ILoggerPort>(sp =>
        {
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<EventGridLoggerAdapter>>();
            return new EventGridLoggerAdapter(
                eventGridClient,
                servicioOrigen,
                httpContextAccessor,
                logger);
        });

        return services;
    }

    /// <summary>
    /// Registra el sistema de auditoría con Event Grid usando configuración desde IConfiguration.
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="servicioOrigen">Nombre del servicio que genera los eventos de auditoría</param>
    /// <returns>IServiceCollection para encadenar llamadas</returns>
    public static IServiceCollection AddEventGridAuditoria(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigen)
    {
        if (services == null)
            throw new ArgumentNullException(nameof(services));
        if (configuration == null)
            throw new ArgumentNullException(nameof(configuration));
        if (string.IsNullOrWhiteSpace(servicioOrigen))
            throw new ArgumentException("El nombre del servicio no puede estar vacío", nameof(servicioOrigen));

        // 1. Registrar HttpContextAccessor (necesario para correlacionId, usuario, IP)
        services.AddHttpContextAccessor();

        // 2. Obtener configuración de Event Grid para auditoría
        var eventGridEndpoint = configuration["EventGrid:TopicEndpoint"];
        var eventGridKey = configuration["EventGrid:TopicKey"];

        // 3. Validar configuración
        if (string.IsNullOrEmpty(eventGridEndpoint))
        {
            throw new InvalidOperationException(
                "EventGrid TopicEndpoint no configurado. " +
                "Configure 'EventGrid:TopicEndpoint' en appsettings.json");
        }

        if (string.IsNullOrEmpty(eventGridKey))
        {
            throw new InvalidOperationException(
                "EventGrid TopicKey no configurado. " +
                "Configure 'EventGrid:TopicKey' en appsettings.json");
        }

        // 4. Crear EventGridPublisherClient (o reutilizar si ya existe)
        var eventGridClient = services.BuildServiceProvider().GetService<EventGridPublisherClient>();
        
        if (eventGridClient == null)
        {
            eventGridClient = new EventGridPublisherClient(
                new Uri(eventGridEndpoint),
                new AzureKeyCredential(eventGridKey));
            services.AddSingleton(eventGridClient);
        }

        // 5. Registrar IAuditoriaPort
        services.AddScoped<IAuditoriaPort>(sp =>
        {
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<EventGridAuditoriaAdapter>>();
            return new EventGridAuditoriaAdapter(
                eventGridClient,
                servicioOrigen,
                logger,
                httpContextAccessor);
        });

        return services;
    }

    /// <summary>
    /// Registra el sistema de auditoría con Event Grid usando un cliente existente.
    /// Útil cuando ya tienes un EventGridPublisherClient configurado y quieres reutilizarlo.
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="eventGridClient">Cliente de Event Grid ya configurado</param>
    /// <param name="servicioOrigen">Nombre del servicio que genera los eventos de auditoría</param>
    /// <returns>IServiceCollection para encadenar llamadas</returns>
    public static IServiceCollection AddEventGridAuditoria(
        this IServiceCollection services,
        EventGridPublisherClient eventGridClient,
        string servicioOrigen)
    {
        if (services == null)
            throw new ArgumentNullException(nameof(services));
        if (eventGridClient == null)
            throw new ArgumentNullException(nameof(eventGridClient));
        if (string.IsNullOrWhiteSpace(servicioOrigen))
            throw new ArgumentException("El nombre del servicio no puede estar vacío", nameof(servicioOrigen));

        // Registrar HttpContextAccessor
        services.AddHttpContextAccessor();

        // Registrar IAuditoriaPort
        services.AddScoped<IAuditoriaPort>(sp =>
        {
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILogger<EventGridAuditoriaAdapter>>();
            return new EventGridAuditoriaAdapter(
                eventGridClient,
                servicioOrigen,
                logger,
                httpContextAccessor);
        });

        return services;
    }
}

