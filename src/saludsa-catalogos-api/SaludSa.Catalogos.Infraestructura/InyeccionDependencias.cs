using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Catalogos.Infraestructura.Adaptadores;
using SaludSa.Catalogos.Infraestructura.Persistencia;
using SaludSa.Catalogos.Infraestructura.Repositorios;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;
using StackExchange.Redis;

namespace SaludSa.Catalogos.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraCatalogos(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Cliente HTTP para Affinity
        services.AddHttpClient<IAffinityClientePort, AffinityClienteAdapter>();

        // Redis
        var redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var config = ConfigurationOptions.Parse(redisConnection);
            config.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(config);
        });

        services.AddSingleton<ICachePort, RedisCacheAdapter>();

        // Entity Framework - DbContext para Catálogos
        // La cadena de conexión viene de Key Vault con la clave AZURE-SQ--CONS
        var connectionString = configuration["AZURE-SQ:CONS"];
        if (!string.IsNullOrEmpty(connectionString))
        {
            services.AddDbContext<CatalogosDbContext>(options =>
                options.UseSqlServer(connectionString,
                    sqlOptions => sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null)));
        }

        // Repositorios
        services.AddScoped<ICatalogoMaestroRepositoryPort, CatalogoMaestroRepository>();
        services.AddScoped<ICatalogoDetalleRepositoryPort, CatalogoDetalleRepository>();

        return services;
    }
}


