using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Catalogos.Infraestructura.Adaptadores;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.Catalogos.Infraestructura.Mapping;
using SaludSa.Catalogos.Infraestructura.Servicios;
using SaludSa.Catalogos.Infraestructura.Persistencia;
using SaludSa.Catalogos.Infraestructura.Repositorios;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Compartido.Infraestructura.Persistencia;
using SaludSa.Compartido.Logging.KeyVault;
using StackExchange.Redis;

namespace SaludSa.Catalogos.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura (Adaptadores, AutoMapper)
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraCatalogos(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ==================== AUTOMAPPER ====================
        services.AddAutoMapper(typeof(CatalogoMappingProfile));
        
        // Cliente HTTP compartido para Affinity (arquitectura hexagonal)
        services.AgregarAffinityCliente(configuration);
        
        // Servicio específico de catálogos que usa el cliente compartido
        services.AddScoped<IServicioAffinityCliente, ServicioAffinityCliente>();

        // Redis - Obtener conexión desde Key Vault (Affinity:Redis)
        var redisConnection = configuration["Affinity:Redis"] 
            ?? configuration.GetConnectionString("Redis") 
            ?? throw new InvalidOperationException(
                "Redis connection string not found. " +
                "Add 'Affinity--Redis' to Key Vault or 'ConnectionStrings:Redis' to appsettings.json");
        
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var config = ConfigurationOptions.Parse(redisConnection);
            config.AbortOnConnectFail = false;
            config.ConnectTimeout = 10000; // 10 segundos
            config.SyncTimeout = 5000;     // 5 segundos
            return ConnectionMultiplexer.Connect(config);
        });

        services.AddSingleton<IServicioCache, ServicioCacheRedis>();
        services.AddSingleton<IServicioEstadoPrecarga, ServicioEstadoPrecargaRedis>();

        // Entity Framework - DbContext para Catálogos
        // La cadena de conexión viene de Key Vault usando IServicioKeyVault
        services.AddDbContext<CatalogosDbContext>((sp, options) =>
        {
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var secretName = configuration["KeyVault:SqlConnectionSecretName"]
                ?? throw new InvalidOperationException(
                    "KeyVault:SqlConnectionSecretName no está configurado. ");
            var connectionString = keyVault.ObtenerSecretoAsync(secretName)
                .GetAwaiter().GetResult();

            options.UseSqlServer(connectionString,
                sqlOptions => sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null));

            var servicioOrigen = configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Catalogos.Api";
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            options.AddInterceptors(new RellenarAuditoriaEntidadInterceptor(httpContextAccessor));
            var auditoria = sp.GetService<IAuditoriaPort>();
            if (auditoria != null)
            {
                options.AddInterceptors(new AuditoriaInterceptor(auditoria, httpContextAccessor, servicioOrigen));
            }
        });

        // Repositorios
        services.AddScoped<ICatalogoRepositorio, CatalogoRepositorio>();
        services.AddScoped<ICatalogoDetalleRepositorio, CatalogoDetalleRepositorio>();

        // Servicios de dominio (Arquitectura Hexagonal)
        services.AddSingleton<ITransformadorParametrosServicio, TransformadorParametrosServicio>();
        services.AddSingleton<IConstruccionClaveCacheServicio, ConstruccionClaveCacheServicio>();
        services.AddSingleton<IDeterminadorErrorServicio, DeterminadorErrorServicio>();

        // Puertos (Adaptadores)
        services.AddHttpContextAccessor();
        services.AddScoped<IProveedorIdTrace, ProveedorIdTrace>();
        services.AddScoped<IProveedorParametrosQuery, ProveedorParametrosQuery>();

        return services;
    }
}

