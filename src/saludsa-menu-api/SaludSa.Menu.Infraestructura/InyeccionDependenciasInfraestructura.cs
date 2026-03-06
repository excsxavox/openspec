using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.Compartido.Infraestructura.Persistencia;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Menu.Core.Puertos.Salida;
using SaludSa.Menu.Infraestructura.Grpc;
using SaludSa.Menu.Infraestructura.Persistencia;
using SaludSa.Menu.Infraestructura.Repositorios;

namespace SaludSa.Menu.Infraestructura;

/// <summary>
/// Configuración de inyección de dependencias para la capa de Infraestructura
/// </summary>
public static class InyeccionDependenciasInfraestructura
{
    /// <summary>
    /// Agrega los servicios de infraestructura (DbContext, repositorios) al contenedor de dependencias
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarInfraestructuraMenu(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext usando Key Vault
        services.AddDbContext<MenuContextoDb>((sp, options) =>
        {
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var secretName = configuration["KeyVault:MenuConnectionSecret"]
                ?? "MenuDatabase";
            var cadenaConexion = keyVault.ObtenerSecretoAsync(secretName)
                .GetAwaiter().GetResult();

            options.UseSqlServer(cadenaConexion, sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                sqlOptions.MigrationsAssembly(typeof(MenuContextoDb).Assembly.FullName);
            });

            var servicioOrigen = configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Menu.Api";
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            options.AddInterceptors(new RellenarAuditoriaEntidadInterceptor(httpContextAccessor));
            var auditoria = sp.GetService<IAuditoriaPort>();
            if (auditoria != null)
            {
                options.AddInterceptors(new AuditoriaInterceptor(auditoria, httpContextAccessor, servicioOrigen));
            }
        });

        // Cliente gRPC de Perfil
        services.AgregarClienteGrpcPerfil(configuration);
        services.AddScoped<IClientePerfilGrpc, ClientePerfilGrpc>();

        // Servicio de normalización de rutas (requerido por RepositorioValidacionPermisos)
        services.AddScoped<IServicioNormalizacionRutas, ServicioNormalizacionRutas>();

        // Repositorios
        services.AddScoped<IComponenteUIRepositorio, ComponenteUIRepositorio>();
        services.AddScoped<IPermisoRepositorio, PermisoRepositorio>();
        services.AddScoped<IComponenteUiPermisoRepositorio, ComponenteUiPermisoRepositorio>();
        services.AddScoped<IParametrizacionVentanaRepositorio, ParametrizacionVentanaRepositorio>();
        services.AddScoped<IRepositorioValidacionPermisos, RepositorioValidacionPermisos>();

        return services;
    }
}

