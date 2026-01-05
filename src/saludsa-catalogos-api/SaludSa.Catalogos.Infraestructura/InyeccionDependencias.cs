using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Catalogos.Infraestructura.Adaptadores;
using SaludSa.Catalogos.Infraestructura.Mapping;
using SaludSa.Catalogos.Infraestructura.Servicios;
using SaludSa.Catalogos.Infraestructura.Persistencia;
using SaludSa.Catalogos.Infraestructura.Repositorios;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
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
        // Cliente HTTP para Affinity
        services.AddHttpClient<IServicioAffinityCliente, ServicioAffinityCliente>();

        // Redis - Obtener conexión desde Key Vault (Affinity--Redis en Key Vault se accede como Affinity:Redis)
        var redisConnection = configuration["Affinity:Redis"]
            ?? throw new InvalidOperationException(
                "Redis connection string not found. " +
                "Add 'Affinity--Redis' to Key Vault");
        
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var config = ConfigurationOptions.Parse(redisConnection);
            config.AbortOnConnectFail = false;
            config.ConnectTimeout = 10000;
            config.SyncTimeout = 5000;
            return ConnectionMultiplexer.Connect(config);
        });

        services.AddSingleton<IServicioCache, ServicioCacheRedis>();

        // Entity Framework - DbContext para Catálogos
        // En desarrollo: usa ConnectionStrings:Catalogos desde appsettings.Development.json
        // En producción: usa Key Vault con la clave AZURE-SQ--CATALOGOS (se accede como AZURE-SQ:CATALOGOS)
        var connectionString = configuration.GetConnectionString("Catalogos")
            ?? configuration["AZURE-SQ:CATALOGOS"]
            ?? throw new InvalidOperationException(
                "Database connection string not found. " +
                "Configure 'ConnectionStrings:Catalogos' in appsettings.Development.json " +
                "or add 'AZURE-SQ--CATALOGOS' to Key Vault");
        
        services.AddDbContext<CatalogosDbContext>(options =>
            options.UseSqlServer(connectionString,
                sqlOptions => 
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                    sqlOptions.MigrationsAssembly(typeof(CatalogosDbContext).Assembly.FullName);
                }));

        // Repositorios
        services.AddScoped<ICatalogoMaestroRepositorio, CatalogoMaestroRepositorio>();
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

