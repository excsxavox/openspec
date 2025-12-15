using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Catalogos.Infraestructura.Adaptadores;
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

        return services;
    }
}


