using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using StackExchange.Redis;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Servicios;
using SaludSa.Autenticacion.Infraestructura.Servicios;
using SaludSa.Usuarios.Api.Grpc;

namespace SaludSa.Autenticacion.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura.
    /// La auditoría se maneja vía Event Grid → Azure Function → Table Storage.
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraAutenticacion(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Redis para estados OAuth y sesiones
        var redisConnectionString = configuration["Redis:Conexion"]
            ?? throw new InvalidOperationException("Redis:Conexion no configurado");

        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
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
            ?? "http://localhost:5012";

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

        // Servicios de dominio
        services.AddScoped<IValidadorCorreoServicio, ValidadorCorreoServicio>();
        services.AddScoped<IConstruitorUrlOAuthServicio, ConstruitorUrlOAuthServicio>();
        services.AddScoped<IServicioEstadoOAuth, ServicioEstadoOAuthRedis>();
        services.AddScoped<IServicioClienteUsuarios, ServicioClienteUsuariosGrpc>();
        services.AddScoped<IServicioGeneradorToken, ServicioGeneradorTokenJwt>();
        services.AddScoped<IServicioIntercambioToken, ServicioIntercambioTokenMicrosoft>();

        return services;
    }
}
