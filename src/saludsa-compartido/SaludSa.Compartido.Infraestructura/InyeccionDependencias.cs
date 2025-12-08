using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.EventGrid;

namespace SaludSa.Compartido.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios compartidos de infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraCompartida(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Servicios de Hash
        services.AddSingleton<IServicioHash, ServicioHash>();

        // Servicios de Encriptación
        var claveEncriptacion = configuration["Seguridad:ClaveEncriptacion"] 
            ?? throw new InvalidOperationException("La clave de encriptación no está configurada");
        services.AddSingleton<IServicioEncriptacion>(sp => new ServicioEncriptacion(claveEncriptacion));

        return services;
    }

    /// <summary>
    /// Registra servicios de logging y auditoría con Event Grid
    /// </summary>
    public static IServiceCollection AgregarLoggingEventGrid(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigen)
    {
        // Configurar Logging con Event Grid
        services.AddEventGridLogging(configuration, servicioOrigen);

        // Configurar Auditoría con Event Grid
        services.AddEventGridAuditoria(configuration, servicioOrigen);

        return services;
    }

    /// <summary>
    /// Registra solo el servicio de logging con Event Grid (sin auditoría)
    /// </summary>
    public static IServiceCollection AgregarSoloLoggingEventGrid(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigen)
    {
        services.AddEventGridLogging(configuration, servicioOrigen);
        return services;
    }

    /// <summary>
    /// Registra solo el servicio de auditoría con Event Grid (sin logging)
    /// </summary>
    public static IServiceCollection AgregarSoloAuditoriaEventGrid(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigen)
    {
        services.AddEventGridAuditoria(configuration, servicioOrigen);
        return services;
    }
}
