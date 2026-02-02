using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Grpc.BlobStorage;
using SaludSa.Compartido.Grpc.Catalogos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Grpc.Documentos;
using SaludSa.Compartido.Grpc.Seguridad;
using SaludSa.Compartido.Grpc.Usuarios;

namespace SaludSa.Compartido.Infraestructura;

/// <summary>
/// Extensiones para registrar clientes gRPC en el contenedor de DI
/// </summary>
public static class GrpcExtensions
{
    private const string HttpsScheme = "https://";
    private const string Http2UnencryptedSupportSwitch = "System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport";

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

        // Detectar si es HTTPS (Azure/producción) o HTTP (desarrollo local)
        var isHttps = grpcUrl.StartsWith(HttpsScheme, StringComparison.OrdinalIgnoreCase);

        // Habilitar HTTP/2 sin TLS para desarrollo local (localhost)
        // Esto es necesario porque gRPC requiere HTTP/2, pero por defecto HTTP/2 requiere TLS
        if (!isHttps)
        {
            AppContext.SetSwitch(Http2UnencryptedSupportSwitch, true);
        }

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<CatalogosGrpc.CatalogosGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            var handler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
            };

            // En desarrollo, ignorar errores de certificado SSL para permitir certificados autofirmados
            // SOLO para desarrollo local, NO usar en producción
            if (!isHttps || grpcUrl.Contains("localhost", StringComparison.OrdinalIgnoreCase))
            {
                handler.SslOptions = new System.Net.Security.SslClientAuthenticationOptions
                {
                    RemoteCertificateValidationCallback = (sender, certificate, chain, sslPolicyErrors) =>
                    {
                        // En desarrollo local, aceptar cualquier certificado
                        // En producción, esto debería validar correctamente
                        return true;
                    }
                };
            }

            options.HttpHandler = handler;

            // SIEMPRE forzar HTTP/2 para gRPC (requerido por el protocolo)
            // gRPC requiere HTTP/2, independientemente de si es HTTP o HTTPS
            options.HttpVersion = new Version(2, 0);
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

    /// <summary>
    /// Registra el cliente gRPC de Documentos con configuración desde IConfiguration
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="configKey">Clave de configuración (default: "gRPC:DocumentosUrl")</param>
    /// <param name="opcionesSection">Sección de configuración para opciones PDF (default: "Pdf")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    public static IServiceCollection AgregarClienteGrpcDocumentos(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:DocumentosUrl",
        string opcionesSection = "Pdf")
    {
        var grpcUrl = configuration[configKey];

        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new InvalidOperationException(
                $"La configuración '{configKey}' no está definida en appsettings.json. " +
                $"Agrega la sección: {{ \"gRPC\": {{ \"DocumentosUrl\": \"http://localhost:5010\" }} }}");
        }

        // Registrar opciones de PDF desde configuración
        services.Configure<SaludSa.Compartido.Grpc.Contratos.OpcionesPdf>(configuration.GetSection(opcionesSection));

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<DocumentosGrpc.DocumentosGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            var handler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
            };

            options.HttpHandler = handler;
        });

        // Registrar el wrapper/cliente amigable
        services.AddScoped<IDocumentosGrpcClient, DocumentosGrpcClient>();

        return services;
    }

    public static IServiceCollection AgregarClienteGrpcSeguridad(
        this IServiceCollection services,
        string grpcUrl)
    {
        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new ArgumentNullException(nameof(grpcUrl),
                "La URL del servicio gRPC de Seguridad es requerida");
        }

        // Detectar si es HTTPS (Azure/producción) o HTTP (desarrollo local)
        var isHttps = grpcUrl.StartsWith(HttpsScheme, StringComparison.OrdinalIgnoreCase);

        // Habilitar HTTP/2 sin TLS para desarrollo local (localhost)
        // Esto es necesario porque gRPC requiere HTTP/2, pero por defecto HTTP/2 requiere TLS
        if (!isHttps)
        {
            AppContext.SetSwitch(Http2UnencryptedSupportSwitch, true);
        }

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<SeguridadGrpc.SeguridadGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            var handler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
            };

            options.HttpHandler = handler;

            // Para HTTP sin TLS, forzar HTTP/2
            if (!isHttps)
            {
                options.HttpVersion = new Version(2, 0);
            }
        });

        // Registrar el wrapper/cliente amigable
        services.AddScoped<ISeguridadGrpcClient, SeguridadGrpcClient>();

        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Seguridad con configuración desde IConfiguration
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="configKey">Clave de configuración (default: "gRPC:SeguridadUrl")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En appsettings.json
    /// {
    ///   "gRPC": {
    ///     "SeguridadUrl": "http://localhost:5009"
    ///   }
    /// }
    /// 
    /// // En Program.cs
    /// builder.Services.AgregarClienteGrpcSeguridad(builder.Configuration);
    /// </code>
    /// </example>
    public static IServiceCollection AgregarClienteGrpcSeguridad(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:SeguridadUrl")
    {
        var grpcUrl = configuration[configKey];

        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new InvalidOperationException(
                $"La configuración '{configKey}' no está definida en appsettings.json. " +
                $"Agrega la sección: {{ \"gRPC\": {{ \"SeguridadUrl\": \"http://localhost:5009\" }} }}");
        }

        return services.AgregarClienteGrpcSeguridad(grpcUrl);
    }

    /// <summary>
    /// Registra el cliente gRPC de Usuarios en el contenedor de DI
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="grpcUrl">URL del servicio gRPC de Usuarios (ej: http://localhost:5007)</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En Program.cs
    /// builder.Services.AgregarClienteGrpcUsuarios("http://localhost:5007");
    /// 
    /// // O desde configuración
    /// builder.Services.AgregarClienteGrpcUsuarios(builder.Configuration);
    /// </code>
    /// </example>
    public static IServiceCollection AgregarClienteGrpcUsuarios(
        this IServiceCollection services,
        string grpcUrl)
    {
        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new ArgumentNullException(nameof(grpcUrl),
                "La URL del servicio gRPC de Usuarios es requerida");
        }

        // Detectar si es HTTPS (Azure/producción) o HTTP (desarrollo local)
        var isHttps = grpcUrl.StartsWith(HttpsScheme, StringComparison.OrdinalIgnoreCase);

        // Habilitar HTTP/2 sin TLS para desarrollo local (localhost)
        if (!isHttps)
        {
            AppContext.SetSwitch(Http2UnencryptedSupportSwitch, true);
        }

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<UsuariosGrpc.UsuariosGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            var handler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
            };

            options.HttpHandler = handler;

            // Para HTTP sin TLS, forzar HTTP/2
            if (!isHttps)
            {
                options.HttpVersion = new Version(2, 0);
            }
        });

        // Registrar el wrapper/cliente amigable
        services.AddScoped<IUsuariosGrpcClient, UsuariosGrpcClient>();

        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Usuarios con configuración desde IConfiguration
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="configKey">Clave de configuración (default: "gRPC:UsuariosUrl")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En appsettings.json
    /// {
    ///   "gRPC": {
    ///     "UsuariosUrl": "http://localhost:5007"
    ///   }
    /// }
    /// 
    /// // En Program.cs
    /// builder.Services.AgregarClienteGrpcUsuarios(builder.Configuration);
    /// </code>
    /// </example>
    public static IServiceCollection AgregarClienteGrpcUsuarios(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:UsuariosUrl")
    {
        var grpcUrl = configuration[configKey];

        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new InvalidOperationException(
                $"La configuración '{configKey}' no está definida en appsettings.json. " +
                $"Agrega la sección: {{ \"gRPC\": {{ \"UsuariosUrl\": \"http://localhost:5007\" }} }}");
        }

        return services.AgregarClienteGrpcUsuarios(grpcUrl);
    }

    /// <summary>
    /// Registra el cliente gRPC de Blob Storage en el contenedor de DI
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="grpcUrl">URL del servicio gRPC de Blob Storage (ej: http://localhost:5010)</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En Program.cs
    /// builder.Services.AgregarClienteGrpcBlobStorage("http://localhost:5010");
    /// 
    /// // O desde configuración
    /// builder.Services.AgregarClienteGrpcBlobStorage(builder.Configuration);
    /// </code>
    /// </example>
    public static IServiceCollection AgregarClienteGrpcBlobStorage(
        this IServiceCollection services,
        string grpcUrl)
    {
        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new ArgumentNullException(nameof(grpcUrl),
                "La URL del servicio gRPC de Blob Storage es requerida");
        }

        // Detectar si es HTTPS (Azure/producción) o HTTP (desarrollo local)
        var isHttps = grpcUrl.StartsWith(HttpsScheme, StringComparison.OrdinalIgnoreCase);

        // Habilitar HTTP/2 sin TLS para desarrollo local (localhost)
        if (!isHttps)
        {
            AppContext.SetSwitch(Http2UnencryptedSupportSwitch, true);
        }

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<BlobStorageGrpc.BlobStorageGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            var handler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30),
                ConnectTimeout = TimeSpan.FromSeconds(10)
            };

            options.HttpHandler = handler;

            // Para HTTP sin TLS, forzar HTTP/2
            if (!isHttps)
            {
                options.HttpVersion = new Version(2, 0);
            }
        });

        // Registrar el wrapper/cliente amigable
        services.AddScoped<IBlobStorageGrpcClient, BlobStorageGrpcClient>();

        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Blob Storage con configuración desde IConfiguration
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="configKey">Clave de configuración (default: "gRPC:BlobStorageUrl")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En appsettings.json
    /// {
    ///   "gRPC": {
    ///     "BlobStorageUrl": "http://localhost:5010"
    ///   }
    /// }
    /// 
    /// // En Program.cs
    /// builder.Services.AgregarClienteGrpcBlobStorage(builder.Configuration);
    /// </code>
    /// </example>
    public static IServiceCollection AgregarClienteGrpcBlobStorage(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:BlobStorageUrl")
    {
        var grpcUrl = configuration[configKey];

        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new InvalidOperationException(
                $"La configuración '{configKey}' no está definida en appsettings.json. " +
                $"Agrega la sección: {{ \"gRPC\": {{ \"BlobStorageUrl\": \"http://localhost:5010\" }} }}");
        }

        return services.AgregarClienteGrpcBlobStorage(grpcUrl);
    }
}

