using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using StackExchange.Redis;
using Grpc.Net.Client;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Infraestructura.Servicios;
using SaludSa.Autenticacion.Infraestructura.Repositorios;
using SaludSa.Autenticacion.Infraestructura.Persistencia;
using SaludSa.Compartido.Grpc.Usuarios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Autenticacion;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Compartido.Infraestructura.Persistencia;

namespace SaludSa.Autenticacion.Infraestructura;

/// <summary>
/// Configuración de inyección de dependencias para la capa de Infraestructura
/// </summary>
public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura (DbContext, repositorios, servicios externos)
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    /// <exception cref="InvalidOperationException">Si faltan configuraciones requeridas</exception>
    public static IServiceCollection AgregarInfraestructuraAutenticacion(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext para Autenticación usando KeyVault (igual que Menu)
        var servicioOrigen = configuration["Auditoria:ServicioOrigen"]
            ?? throw new InvalidOperationException(
                "La configuración 'Auditoria:ServicioOrigen' es requerida. Agregue esta configuración en appsettings.json");

        services.AddDbContext<AutenticacionContextoDb>((sp, options) =>
        {
            // Obtener conexión desde KeyVault
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var secretName = configuration["KeyVault:ConnectionSecret"]
                ?? throw new InvalidOperationException(
                    "La configuración 'KeyVault:ConnectionSecret' es requerida. Agregue esta configuración en appsettings.json");
            var connectionString = keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();

            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
                sqlOptions.CommandTimeout(30);
            });

            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            options.AddInterceptors(new RellenarAuditoriaEntidadInterceptor(httpContextAccessor));

            var auditoria = sp.GetService<IAuditoriaPort>();
            if (auditoria != null)
            {
                options.AddInterceptors(new AuditoriaInterceptor(auditoria, httpContextAccessor, servicioOrigen));
            }
        });

        // Redis - obtener conexión desde Key Vault
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var secretName = configuration["KeyVault:RedisConnectionSecret"]
                ?? throw new InvalidOperationException(
                    "La configuración 'KeyVault:RedisConnectionSecret' es requerida. Agregue esta configuración en appsettings.json");
            var redisConnectionString = keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();

            var config = ConfigurationOptions.Parse(redisConnectionString);
            config.AbortOnConnectFail = false;
            config.ConnectRetry = 3;
            config.ConnectTimeout = 5000;
            return ConnectionMultiplexer.Connect(config);
        });

        // HttpClient para OAuth
        services.AddHttpClient("MicrosoftOAuth", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Cliente gRPC para Usuarios.Service
        var usuariosGrpcUrl = configuration["gRPC:ServicioUsuariosUrl"]
            ?? throw new InvalidOperationException(
                "La configuración 'gRPC:ServicioUsuariosUrl' es requerida. Agregue esta configuración en appsettings.json");

        services.AddGrpcClient<UsuariosGrpc.UsuariosGrpcClient>(options =>
        {
            options.Address = new Uri(usuariosGrpcUrl);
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

        // Servicio de normalización de rutas (requerido para validación de permisos)
        services.AddScoped<IServicioNormalizacionRutas, ServicioNormalizacionRutas>();

        // Cliente gRPC para Menu API (Permisos)
        services.AgregarClienteGrpcPermisos(configuration, "gRPC:MenuUrl");

        // Cliente gRPC para Perfil API (para obtener ComponentesUI del usuario)
        services.AgregarClienteGrpcPerfil(configuration, "gRPC:PerfilUrl");

        // Servicios de dominio
        services.AddSingleton<Core.Autenticacion.Dominio.Servicios.IProveedorConfiguracionJwt, ProveedorConfiguracionJwt>();
        services.AddScoped<IProveedorConfiguracionOAuth, ProveedorConfiguracionOAuthKeyVault>();
        services.AddScoped<IValidadorCorreoServicio, ValidadorCorreoServicio>();
        services.AddScoped<IConstruitorUrlOAuthServicio, ConstruitorUrlOAuthServicio>();
        services.AddScoped<IServicioEstadoOAuth, ServicioEstadoOAuthRedis>();
        services.AddScoped<IServicioClienteUsuarios, ServicioClienteUsuariosGrpc>();
        services.AddScoped<IServicioGeneradorToken, ServicioGeneradorTokenJwtEncriptado>();
        services.AddScoped<IServicioIntercambioToken, ServicioIntercambioTokenMicrosoft>();
        services.AddScoped<IServicioValidacionSesion, ServicioValidacionSesion>();
        
        // Registrar proveedor compartido de configuración JWT para IServicioValidacionToken
        // (el dominio usa su propio ProveedorConfiguracionJwt con más métodos)
        services.AddSingleton<SaludSa.Compartido.Aplicacion.Abstracciones.IProveedorConfiguracionJwt>(sp =>
        {
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var config = sp.GetRequiredService<IConfiguration>();
            var logger = sp.GetRequiredService<ILoggerPort>();
            return new ProveedorConfiguracionJwtCompartido(keyVault, config, logger);
        });

        // Repositorios
        services.AddScoped<IIntentoIncorrectoRepositorio, IntentoIncorrectoRepositorio>();
        services.AddScoped<IEventoAuditoriaRepositorio, EventoAuditoriaRepositorio>();
        services.AddScoped<ISesionRepositorio, SesionRepositorio>();
        services.AddScoped<IRefreshTokenRepositorio, RefreshTokenRepositorio>();
        services.AddScoped<IUsuarioHistorialAccesoRepositorio, UsuarioHistorialAccesoRepositorio>();

        return services;
    }
}
