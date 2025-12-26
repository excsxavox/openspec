using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Grpc.Catalogos;
using SaludSa.Compartido.Grpc.Clientes;

namespace SaludSa.Compartido.Infraestructura;

/// <summary>
/// Extensiones para registrar clientes gRPC en el contenedor de DI
/// </summary>
public static class GrpcExtensions
{
    /// <summary>
    /// Registra el cliente gRPC de Catalogos en el contenedor de DI
    /// </summary>
    /// <param name="services">Coleccion de servicios</param>
    /// <param name="grpcUrl">URL del servicio gRPC de Catalogos (ej: http://localhost:5006)</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En Program.cs
    /// builder.Services.AgregarClienteGrpcCatalogos("http://localhost:5006");
    /// 
    /// // O desde configuracion
    /// builder.Services.AgregarClienteGrpcCatalogos(builder.Configuration);
    /// </code>
    /// </example>
    public static IServiceCollection AgregarClienteGrpcCatalogos(
        this IServiceCollection services, 
        string grpcUrl)
    {
        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new ArgumentNullException(nameof(grpcUrl), 
                "La URL del servicio gRPC de Catalogos es requerida");
        }

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<CatalogosGrpc.CatalogosGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            // Configuracion para HTTP/2 sin TLS (desarrollo local)
            options.HttpHandler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
            };
        });

        // Registrar el wrapper/cliente amigable
        services.AddScoped<ICatalogosGrpcClient, CatalogosGrpcClient>();

        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Catalogos con configuracion desde IConfiguration
    /// </summary>
    /// <param name="services">Coleccion de servicios</param>
    /// <param name="configuration">Configuracion de la aplicacion</param>
    /// <param name="configKey">Clave de configuracion (default: "gRPC:CatalogosUrl")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En appsettings.json
    /// {
    ///   "gRPC": {
    ///     "CatalogosUrl": "http://localhost:5006"
    ///   }
    /// }
    /// 
    /// // En Program.cs
    /// builder.Services.AgregarClienteGrpcCatalogos(builder.Configuration);
    /// </code>
    /// </example>
    public static IServiceCollection AgregarClienteGrpcCatalogos(
        this IServiceCollection services,
        Microsoft.Extensions.Configuration.IConfiguration configuration,
        string configKey = "gRPC:CatalogosUrl")
    {
        var grpcUrl = configuration[configKey];
        
        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new InvalidOperationException(
                $"La configuracion '{configKey}' no esta definida en appsettings.json. " +
                $"Agrega la seccion: {{ \"gRPC\": {{ \"CatalogosUrl\": \"http://localhost:5006\" }} }}");
        }

        return services.AgregarClienteGrpcCatalogos(grpcUrl);
    }
}

