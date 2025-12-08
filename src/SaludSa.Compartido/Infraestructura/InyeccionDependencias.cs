using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

namespace SaludSa.Compartido.Infraestructura;

/// <summary>
/// Métodos de extensión para registrar servicios compartidos de infraestructura
/// </summary>
public static class InyeccionDependencias
{
    /// <summary>
    /// Registra los servicios de conexión a Microsoft Fabric
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="sectionName">Nombre de la sección en appsettings (default: "Fabric")</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarFabricConnection(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = "Fabric")
    {
        // Registrar opciones de configuración
        services.Configure<FabricConnectionOptions>(
            configuration.GetSection(sectionName));

        // Registrar opciones como singleton para acceso directo
        services.AddSingleton(serviceProvider =>
        {
            var options = new FabricConnectionOptions();
            configuration.GetSection(sectionName).Bind(options);
            return options;
        });

        // Registrar factory de SqlClient
        services.AddScoped<IFabricSqlConnectionFactory>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<FabricConnectionOptions>();
            var logger = serviceProvider.GetService<Microsoft.Extensions.Logging.ILogger<FabricSqlConnectionFactory>>();
            return new FabricSqlConnectionFactory(options, logger);
        });

        return services;
    }

    /// <summary>
    /// Registra el factory de DbContext para Entity Framework Core
    /// </summary>
    /// <typeparam name="TContext">Tipo del DbContext</typeparam>
    /// <param name="services">Colección de servicios</param>
    /// <param name="contextFactory">Factory para crear el DbContext</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarFabricDbContext<TContext>(
        this IServiceCollection services,
        Func<DbContextOptions<TContext>, TContext> contextFactory)
        where TContext : DbContext
    {
        services.AddScoped<IFabricDbContextFactory<TContext>>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<FabricConnectionOptions>();
            var logger = serviceProvider.GetService<ILogger<FabricDbContextFactory<TContext>>>();
            return new FabricDbContextFactory<TContext>(options, contextFactory, logger);
        });

        return services;
    }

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
}

