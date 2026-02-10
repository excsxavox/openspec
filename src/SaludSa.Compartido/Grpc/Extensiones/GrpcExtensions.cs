using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Grpc.BlobStorage;
using SaludSa.Compartido.Grpc.Digitalizacion;
using SaludSa.Compartido.Grpc.Catalogos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Grpc.Documentos;
using SaludSa.Compartido.Grpc.Perfil;
using SaludSa.Compartido.Grpc.Seguridad;
using SaludSa.Compartido.Grpc.Usuarios;
using SaludSa.Compartido.Grpc.Permisos;

namespace SaludSa.Compartido.Infraestructura;

/// <summary>
/// Extensiones para registrar clientes gRPC en el contenedor de DI
/// </summary>
public static class GrpcExtensions
{
    private const string HttpsScheme = "https://";
    private const string Http2UnencryptedSupportSwitch = "System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport";

    /// <summary>
    /// Detecta si la aplicaci?n est? ejecut?ndose en ambiente de desarrollo
    /// </summary>
    private static bool EsAmbienteDesarrollo()
    {
        var ambiente = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ??
                      Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ??
                      "Production";
        
        return ambiente.Equals("Development", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Crea opciones SSL con validaci?n de certificados seg?n el ambiente.
    /// En desarrollo: permite certificados autofirmados pero valida que existan.
    /// En producci?n: validaci?n estricta de certificados (solo acepta certificados v?lidos).
    /// </summary>
    private static System.Net.Security.SslClientAuthenticationOptions? CrearOpcionesSsl()
    {
        var esDesarrollo = EsAmbienteDesarrollo();
        
        return new System.Net.Security.SslClientAuthenticationOptions
        {
            RemoteCertificateValidationCallback = (sender, certificate, chain, sslPolicyErrors) =>
            {
                // Si no hay errores, certificado v?lido - aceptar siempre
                if (sslPolicyErrors == System.Net.Security.SslPolicyErrors.None)
                {
                    return true;
                }

                // En desarrollo: permitir certificados autofirmados pero validar que existan
                if (esDesarrollo)
                {
                    // Aceptar si hay certificado (incluso autofirmado)
                    // Esto permite trabajar con certificados autofirmados en desarrollo local
                    return certificate != null;
                }

                // En producci?n: validaci?n estricta
                // Solo aceptar si no hay errores (ya validado arriba)
                // Si llegamos aqu?, hay errores y estamos en producci?n -> rechazar
                return false;
            }
        };
    }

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

        // Detectar si es HTTPS (Azure/producci?n) o HTTP (desarrollo local)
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
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30),
                SslOptions = isHttps ? CrearOpcionesSsl() : null
            };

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
    /// Registra el cliente gRPC de Documentos con configuraci?n desde IConfiguration
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
    /// <param name="configuration">Configuraci?n de la aplicaci?n</param>
    /// <param name="configKey">Clave de configuraci?n (default: "gRPC:DocumentosUrl")</param>
    /// <param name="opcionesSection">Secci?n de configuraci?n para opciones PDF (default: "Pdf")</param>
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
                $"La configuraci?n '{configKey}' no est? definida en appsettings.json. " +
                $"Agrega la secci?n: {{ \"gRPC\": {{ \"DocumentosUrl\": \"http://localhost:5010\" }} }}");
        }

        // Registrar opciones de PDF desde configuraci?n
        services.Configure<SaludSa.Compartido.Grpc.Contratos.OpcionesPdf>(configuration.GetSection(opcionesSection));

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<DocumentosGrpc.DocumentosGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            var isHttps = grpcUrl.StartsWith(HttpsScheme, StringComparison.OrdinalIgnoreCase);
            var handler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30),
                SslOptions = isHttps ? CrearOpcionesSsl() : null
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

        // Detectar si es HTTPS (Azure/producci?n) o HTTP (desarrollo local)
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
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30),
                SslOptions = isHttps ? CrearOpcionesSsl() : null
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
    /// Registra el cliente gRPC de Seguridad con configuraci?n desde IConfiguration
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
    /// <param name="configuration">Configuraci?n de la aplicaci?n</param>
    /// <param name="configKey">Clave de configuraci?n (default: "gRPC:SeguridadUrl")</param>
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
                $"La configuraci?n '{configKey}' no est? definida en appsettings.json. " +
                $"Agrega la secci?n: {{ \"gRPC\": {{ \"SeguridadUrl\": \"http://localhost:5009\" }} }}");
        }

        return services.AgregarClienteGrpcSeguridad(grpcUrl);
    }

    /// <summary>
    /// Registra el cliente gRPC de Usuarios en el contenedor de DI
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
    /// <param name="grpcUrl">URL del servicio gRPC de Usuarios (ej: http://localhost:5007)</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En Program.cs
    /// builder.Services.AgregarClienteGrpcUsuarios("http://localhost:5007");
    /// 
    /// // O desde configuraci?n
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

        // Detectar si es HTTPS (Azure/producci?n) o HTTP (desarrollo local)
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
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30),
                ConnectTimeout = TimeSpan.FromSeconds(10),
                SslOptions = isHttps ? CrearOpcionesSsl() : null
            };

            options.HttpHandler = handler;

            // SIEMPRE forzar HTTP/2 para gRPC (requerido por el protocolo)
            // gRPC requiere HTTP/2, independientemente de si es HTTP o HTTPS
            options.HttpVersion = new Version(2, 0);
        });

        // Registrar el wrapper/cliente amigable
        services.AddScoped<IUsuariosGrpcClient, UsuariosGrpcClient>();

        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Usuarios con configuraci?n desde IConfiguration
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
    /// <param name="configuration">Configuraci?n de la aplicaci?n</param>
    /// <param name="configKey">Clave de configuraci?n (default: "gRPC:UsuariosUrl")</param>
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
                $"La configuraci?n '{configKey}' no est? definida en appsettings.json. " +
                $"Agrega la secci?n: {{ \"gRPC\": {{ \"UsuariosUrl\": \"http://localhost:5007\" }} }}");
        }

        return services.AgregarClienteGrpcUsuarios(grpcUrl);
    }

    /// <summary>
    /// Registra el cliente gRPC de Blob Storage en el contenedor de DI
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
    /// <param name="grpcUrl">URL del servicio gRPC de Blob Storage (ej: http://localhost:5010)</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En Program.cs
    /// builder.Services.AgregarClienteGrpcBlobStorage("http://localhost:5010");
    /// 
    /// // O desde configuraci?n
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

        // Detectar si es HTTPS (Azure/producci?n) o HTTP (desarrollo local)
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
                ConnectTimeout = TimeSpan.FromSeconds(10),
                SslOptions = isHttps ? CrearOpcionesSsl() : null
            };

            options.HttpHandler = handler;
            
            // SIEMPRE forzar HTTP/2 para gRPC DESPUÉS de configurar el handler
            // gRPC requiere HTTP/2, independientemente de si es HTTP o HTTPS
            // IMPORTANTE: Establecer HttpVersion después del handler para asegurar que se aplique correctamente
            options.HttpVersion = new Version(2, 0);
        });

        // Registrar el wrapper/cliente amigable
        services.AddScoped<IBlobStorageGrpcClient, BlobStorageGrpcClient>();

        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Blob Storage con configuraci?n desde IConfiguration
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
    /// <param name="configuration">Configuraci?n de la aplicaci?n</param>
    /// <param name="configKey">Clave de configuraci?n (default: "gRPC:BlobStorageUrl")</param>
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
                $"La configuraci?n '{configKey}' no est? definida en appsettings.json. " +
                $"Agrega la secci?n: {{ \"gRPC\": {{ \"BlobStorageUrl\": \"http://localhost:5010\" }} }}");
        }

        return services.AgregarClienteGrpcBlobStorage(grpcUrl);
    }

    /// <summary>
    /// Registra el cliente gRPC de Perfil y el servicio para obtener el nombre del perfil activo por usuario (auditorías).
    /// La URL puede venir de appsettings o de Key Vault (secret gRPC--PerfilUrl o clave gRPC:PerfilUrl en config).
    /// Si no está configurada, no se registra el cliente y las auditorías quedarán sin Perfil (no falla el arranque).
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="configKey">Clave de configuración (default: "gRPC:PerfilUrl")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    public static IServiceCollection AgregarClienteGrpcPerfil(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:PerfilUrl")
    {
        var grpcUrl = configuration[configKey];

        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            // No lanzar: permite arranque sin Key Vault o sin secreto; las auditorías tendrán Perfil = null
            return services;
        }

        var isHttps = grpcUrl.StartsWith(HttpsScheme, StringComparison.OrdinalIgnoreCase);
        if (!isHttps)
        {
            AppContext.SetSwitch(Http2UnencryptedSupportSwitch, true);
        }

        services.AddGrpcClient<PerfilGrpc.PerfilGrpcClient>(options =>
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
                SslOptions = isHttps ? CrearOpcionesSsl() : null
            };
            options.HttpHandler = handler;
            if (!isHttps)
            {
                options.HttpVersion = new Version(2, 0);
            }
        });

        services.AddScoped<IObtenerNombrePerfilPorUsuario, ObtenerNombrePerfilPorUsuarioGrpc>();

        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Permisos en el contenedor de DI
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="grpcUrl">URL del servicio gRPC de Permisos (ej: http://localhost:5003)</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    public static IServiceCollection AgregarClienteGrpcPermisos(
        this IServiceCollection services,
        string grpcUrl)
    {
        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new ArgumentNullException(nameof(grpcUrl),
                "La URL del servicio gRPC de Permisos es requerida");
        }

        var isHttps = grpcUrl.StartsWith(HttpsScheme, StringComparison.OrdinalIgnoreCase);
        if (!isHttps)
        {
            AppContext.SetSwitch(Http2UnencryptedSupportSwitch, true);
        }

        services.AddGrpcClient<PermisosGrpc.PermisosGrpcClient>(options =>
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
                SslOptions = isHttps ? CrearOpcionesSsl() : null
            };
            options.HttpHandler = handler;
            if (!isHttps)
            {
                options.HttpVersion = new Version(2, 0);
            }
        });

        services.AddScoped<IServicioValidacionPermisos, PermisosGrpcClient>();

        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Permisos con configuración desde IConfiguration
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="configKey">Clave de configuración (default: "gRPC:PermisosUrl")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    public static IServiceCollection AgregarClienteGrpcPermisos(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:PermisosUrl")
    {
        var grpcUrl = configuration[configKey];

        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new InvalidOperationException(
                $"La configuración '{configKey}' no está definida en appsettings.json. " +
                $"Agrega la sección: {{ \"gRPC\": {{ \"PermisosUrl\": \"http://localhost:5003\" }} }}");
        }

        return services.AgregarClienteGrpcPermisos(grpcUrl);
    }
}

