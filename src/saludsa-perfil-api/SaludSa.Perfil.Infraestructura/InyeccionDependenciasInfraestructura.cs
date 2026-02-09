using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Cache;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Perfil.Core.Puertos;
using SaludSa.Perfil.Infraestructura.Persistencia;
using SaludSa.Perfil.Infraestructura.Repositorios;
using SaludSa.Perfil.Infraestructura.Servicios;
using StackExchange.Redis;

namespace SaludSa.Perfil.Infraestructura;

/// <summary>
/// Configuración de inyección de dependencias para la capa de Infraestructura
/// </summary>
public static class InyeccionDependenciasInfraestructura
{
    /// <summary>
    /// Agrega los servicios de infraestructura (DbContext, repositorios, clientes gRPC) al contenedor de dependencias
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarInfraestructuraPerfil(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext usando Key Vault
        services.AddDbContext<PerfilContextoDb>((sp, options) =>
        {
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var secretName = configuration["KeyVault:PerfilConnectionSecret"]
                ?? "PerfilDatabase";
            var cadenaConexion = keyVault.ObtenerSecretoAsync(secretName)
                .GetAwaiter().GetResult();

            options.UseSqlServer(cadenaConexion, sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                sqlOptions.MigrationsAssembly(typeof(PerfilContextoDb).Assembly.FullName);
            });
        });

        // Repositorios
        services.AddScoped<IRepositorioUsuarioPerfil, RepositorioUsuarioPerfil>();
        services.AddScoped<Core.Puertos.IRepositorioPerfil, Repositorios.RepositorioPerfil>();

        // Cliente gRPC para Menu API
        var menuGrpcUrl = configuration["gRPC:ServicioMenuUrl"]
            ?? throw new InvalidOperationException("La configuración 'gRPC:ServicioMenuUrl' es requerida y no está definida.");

        services.AddGrpcClient<MenuGrpc.MenuGrpcClient>(options =>
        {
            options.Address = new Uri(menuGrpcUrl);
        })
        .ConfigureChannel(channel =>
        {
            channel.HttpHandler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
            };
        });

        services.AddScoped<IServicioMenuExterno, ClienteGrpcMenu>();
        services.AddScoped<IServicioPermisoExterno, ClienteGrpcPermiso>();

        // Cliente gRPC de Permisos (para validación de permisos en middleware)
        var permisosGrpcUrl = configuration["gRPC:ServicioMenuUrl"]
            ?? throw new InvalidOperationException("La configuración 'gRPC:ServicioMenuUrl' es requerida para el cliente de permisos.");
        services.AgregarClienteGrpcPermisos(permisosGrpcUrl);

        // Redis - obtener conexión desde Key Vault para cache de permisos
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var secretName = configuration["KeyVault:RedisConnectionSecret"]
                ?? throw new InvalidOperationException(
                    "La configuración 'KeyVault:RedisConnectionSecret' es requerida. Agregue esta configuración en appsettings.json");
            var redisConnectionString = keyVault.ObtenerSecretoAsync(secretName)
                .GetAwaiter().GetResult();

            var config = ConfigurationOptions.Parse(redisConnectionString);
            config.AbortOnConnectFail = false;
            config.ConnectRetry = 3;
            config.ConnectTimeout = 5000;
            return ConnectionMultiplexer.Connect(config);
        });

        // Cache de permisos e invalidación
        services.AgregarCachePermisos(configuration);
        services.AgregarInvalidacionPermisos();

        return services;
    }
}

