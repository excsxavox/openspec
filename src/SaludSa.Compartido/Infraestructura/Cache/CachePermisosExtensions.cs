using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using IServicioInvalidacionPermisos = SaludSa.Compartido.Aplicacion.Abstracciones.IServicioInvalidacionPermisos;

namespace SaludSa.Compartido.Infraestructura.Cache;

/// <summary>
/// Extensiones para registrar el servicio de cache de permisos
/// </summary>
public static class CachePermisosExtensions
{
    /// <summary>
    /// Registra el servicio de cache de permisos usando Redis.
    /// Requiere que IConnectionMultiplexer esté registrado previamente.
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="configKey">Clave de configuración para TTL (default: "Autorizacion:PermisosTTL")</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En appsettings.json
    /// {
    ///   "Autorizacion": {
    ///     "PermisosTTL": 20  // minutos
    ///   }
    /// }
    /// 
    /// // En Program.cs (después de registrar IConnectionMultiplexer)
    /// builder.Services.AgregarCachePermisos(builder.Configuration);
    /// </code>
    /// </example>
    public static IServiceCollection AgregarCachePermisos(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "Autorizacion:PermisosTTL")
    {
        var ttlMinutos = configuration.GetValue<int>(configKey, 20); // Default: 20 minutos

        services.AddScoped<IServicioCachePermisos>(sp =>
        {
            var redis = sp.GetRequiredService<StackExchange.Redis.IConnectionMultiplexer>();
            var logger = sp.GetRequiredService<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>();
            return new ServicioCachePermisosRedis(redis, logger, ttlMinutos);
        });

        return services;
    }

    /// <summary>
    /// Registra el servicio de cache de permisos con TTL personalizado
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="ttlMinutos">TTL en minutos (default: 20)</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarCachePermisos(
        this IServiceCollection services,
        int ttlMinutos = 20)
    {
        services.AddScoped<IServicioCachePermisos>(sp =>
        {
            var redis = sp.GetRequiredService<StackExchange.Redis.IConnectionMultiplexer>();
            var logger = sp.GetRequiredService<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>();
            return new ServicioCachePermisosRedis(redis, logger, ttlMinutos);
        });

        return services;
    }

    /// <summary>
    /// Registra el servicio de invalidación de permisos
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarInvalidacionPermisos(
        this IServiceCollection services)
    {
        services.AddScoped<IServicioInvalidacionPermisos>(
            sp =>
            {
                var cachePermisos = sp.GetRequiredService<IServicioCachePermisos>();
                var logger = sp.GetRequiredService<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>();
                return new Autorizacion.ServicioInvalidacionPermisos(cachePermisos, logger);
            });

        return services;
    }
}
