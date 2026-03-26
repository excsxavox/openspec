using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.Compartido.Infraestructura.Persistencia;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Perfil.Core.Puertos;
using SaludSa.Perfil.Infraestructura.Persistencia;
using SaludSa.Perfil.Infraestructura.Repositorios;
using SaludSa.Perfil.Infraestructura.Servicios;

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

            var servicioOrigen = configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Perfil.Api";
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            options.AddInterceptors(new RellenarAuditoriaEntidadInterceptor(httpContextAccessor));
            var auditoria = sp.GetService<IAuditoriaPort>();
            if (auditoria != null)
            {
                options.AddInterceptors(new AuditoriaInterceptor(auditoria, httpContextAccessor, servicioOrigen));
            }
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

        return services;
    }
}

