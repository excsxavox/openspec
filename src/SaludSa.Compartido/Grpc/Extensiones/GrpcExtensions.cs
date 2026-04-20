using System.Net.Http;
using GrpcChannelOptions = Grpc.Net.Client.GrpcChannelOptions;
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
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Grpc.Descargas;
using SaludSa.Compartido.Grpc.MotorReglas;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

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
    /// Configura el handler HTTP para clientes gRPC con las opciones est?ndar.
    /// </summary>
    private static SocketsHttpHandler CrearHttpHandler(string grpcUrl, TimeSpan? connectTimeout = null)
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

        if (connectTimeout.HasValue)
        {
            handler.ConnectTimeout = connectTimeout.Value;
        }

        return handler;
    }

    /// <summary>
    /// Configura el canal gRPC con las opciones est?ndar.
    /// </summary>
    private static void ConfigurarCanalGrpc(GrpcChannelOptions options, string grpcUrl, TimeSpan? connectTimeout = null)
    {
        var isHttps = grpcUrl.StartsWith(HttpsScheme, StringComparison.OrdinalIgnoreCase);
        
        options.HttpHandler = CrearHttpHandler(grpcUrl, connectTimeout);

        // Para HTTP sin TLS, forzar HTTP/2
        if (!isHttps)
        {
            options.HttpVersion = new Version(2, 0);
        }
    }

    /// <summary>
    /// Habilita HTTP/2 sin TLS si la URL no es HTTPS.
    /// </summary>
    private static void HabilitarHttp2SinTlsSiEsNecesario(string grpcUrl)
    {
        var isHttps = grpcUrl.StartsWith(HttpsScheme, StringComparison.OrdinalIgnoreCase);
        if (!isHttps)
        {
            AppContext.SetSwitch(Http2UnencryptedSupportSwitch, true);
        }
    }

    /// <summary>
    /// Registra un cliente gRPC con la URL indicada: valida la URL, habilita HTTP/2 sin TLS si aplica y configura el canal.
    /// </summary>
    /// <typeparam name="TClient">Tipo del cliente gRPC generado por protobuf</typeparam>
    /// <param name="services">Colección de servicios</param>
    /// <param name="grpcUrl">URL base del servicio gRPC</param>
    /// <param name="nombreServicioParaError">Nombre del servicio para el mensaje de error si la URL es inválida</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    private static IServiceCollection RegistrarClienteGrpcConUrl<TClient>(
        this IServiceCollection services,
        string grpcUrl,
        string nombreServicioParaError)
        where TClient : class
    {
        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new ArgumentNullException(nameof(grpcUrl),
                $"La URL del servicio gRPC de {nombreServicioParaError} es requerida");
        }

        HabilitarHttp2SinTlsSiEsNecesario(grpcUrl);
        services.AddGrpcClient<TClient>(options => options.Address = new Uri(grpcUrl))
            .ConfigureChannel(options => ConfigurarCanalGrpc(options, grpcUrl));
        return services;
    }

    /// <summary>
    /// Obtiene la URL de configuraci?n o lanza una excepci?n si no est? definida.
    /// </summary>
    private static string ObtenerUrlDesdeConfiguracion(IConfiguration configuration, string configKey)
    {
        var grpcUrl = configuration[configKey];

        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            var claveSinPrefijo = configKey.Replace("gRPC:", "", StringComparison.OrdinalIgnoreCase);
            throw new InvalidOperationException(
                $"La configuraci?n '{configKey}' no est? definida en appsettings.json. " +
                $"Agrega la secci?n: {{ \"gRPC\": {{ \"{claveSinPrefijo}\": \"<url-del-servicio>\" }} }}");
        }

        return grpcUrl;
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

        HabilitarHttp2SinTlsSiEsNecesario(grpcUrl);

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<CatalogosGrpc.CatalogosGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            ConfigurarCanalGrpc(options, grpcUrl);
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
        var grpcUrl = ObtenerUrlDesdeConfiguracion(configuration, configKey);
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
        var grpcUrl = ObtenerUrlDesdeConfiguracion(configuration, configKey);

        // Registrar opciones de PDF desde configuraci?n
        services.Configure<SaludSa.Compartido.Grpc.Contratos.OpcionesPdf>(configuration.GetSection(opcionesSection));

        HabilitarHttp2SinTlsSiEsNecesario(grpcUrl);

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<DocumentosGrpc.DocumentosGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            ConfigurarCanalGrpc(options, grpcUrl);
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

        HabilitarHttp2SinTlsSiEsNecesario(grpcUrl);

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<SeguridadGrpc.SeguridadGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            ConfigurarCanalGrpc(options, grpcUrl);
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
        var grpcUrl = ObtenerUrlDesdeConfiguracion(configuration, configKey);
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

        HabilitarHttp2SinTlsSiEsNecesario(grpcUrl);
        services.AddGrpcClient<UsuariosGrpc.UsuariosGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            ConfigurarCanalGrpc(options, grpcUrl);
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
        var grpcUrl = ObtenerUrlDesdeConfiguracion(configuration, configKey);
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

        HabilitarHttp2SinTlsSiEsNecesario(grpcUrl);

        // Registrar el cliente gRPC generado por protobuf
        services.AddGrpcClient<BlobStorageGrpc.BlobStorageGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            ConfigurarCanalGrpc(options, grpcUrl, TimeSpan.FromSeconds(10));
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
        var grpcUrl = ObtenerUrlDesdeConfiguracion(configuration, configKey);
        return services.AgregarClienteGrpcBlobStorage(grpcUrl);
    }

    /// <summary>
    /// Registra el cliente gRPC de Conexi?n Externa en el contenedor de DI
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
    /// <param name="grpcUrl">URL del servicio gRPC de Conexi?n Externa (ej: http://localhost:7012)</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    public static IServiceCollection AgregarClienteGrpcConexionExterna(
        this IServiceCollection services,
        string grpcUrl)
    {
        services.RegistrarClienteGrpcConUrl<ConexionExternaGrpc.ConexionExternaGrpcClient>(grpcUrl, "Conexión Externa");
        services.AddScoped<IConexionExternaGrpcClient, ConexionExternaGrpcClient>();
        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Conexi?n Externa con configuraci?n desde IConfiguration
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
    /// <param name="configuration">Configuraci?n de la aplicaci?n</param>
    /// <param name="configKey">Clave de configuraci?n (default: "gRPC:ConexionExternaUrl")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    public static IServiceCollection AgregarClienteGrpcConexionExterna(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:ConexionExternaUrl")
    {
        var grpcUrl = ObtenerUrlDesdeConfiguracion(configuration, configKey);
        return services.AgregarClienteGrpcConexionExterna(grpcUrl);
    }

    /// <summary>
    /// Registra el cliente gRPC del Motor de Reglas (mismo host que Conexión Externa).
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="grpcUrl">URL del servicio gRPC (ej: http://localhost:7012)</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    public static IServiceCollection AgregarClienteGrpcMotorReglas(
        this IServiceCollection services,
        string grpcUrl)
    {
        return services.RegistrarClienteGrpcConUrl<MotorReglasGrpc.MotorReglasGrpcClient>(grpcUrl, "Motor de Reglas");
    }

    /// <summary>
    /// Registra el cliente gRPC de Perfil y el servicio para obtener el nombre del perfil activo por usuario (auditor?as).
    /// La URL puede venir de appsettings o de Key Vault (secret gRPC--PerfilUrl o clave gRPC:PerfilUrl en config).
    /// Si no est? configurada, no se registra el cliente y las auditor?as quedar?n sin Perfil (no falla el arranque).
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
    /// <param name="configuration">Configuraci?n de la aplicaci?n</param>
    /// <param name="configKey">Clave de configuraci?n (default: "gRPC:PerfilUrl")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    public static IServiceCollection AgregarClienteGrpcPerfil(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:PerfilUrl")
    {
        var grpcUrl = configuration[configKey];

        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            // No lanzar: permite arranque sin Key Vault o sin secreto; las auditor?as tendr?n Perfil = null
            return services;
        }

        HabilitarHttp2SinTlsSiEsNecesario(grpcUrl);

        services.AddGrpcClient<PerfilGrpc.PerfilGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            ConfigurarCanalGrpc(options, grpcUrl, TimeSpan.FromSeconds(10));
        });

        services.AddScoped<IObtenerNombresPerfilesPorIds, ObtenerNombresPerfilesPorIdsGrpc>();
        services.AddScoped<IObtenerNombrePerfilPorUsuario, ObtenerNombrePerfilPorUsuarioGrpc>();
        services.AddScoped<IObtenerNombrePerfilPorId, ObtenerNombrePerfilPorIdGrpc>();

        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Permisos en el contenedor de DI
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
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
    /// Registra el cliente gRPC de Permisos con configuraci?n desde IConfiguration
    /// </summary>
    /// <param name="services">Colecci?n de servicios</param>
    /// <param name="configuration">Configuraci?n de la aplicaci?n</param>
    /// <param name="configKey">Clave de configuraci?n (default: "gRPC:PermisosUrl")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    public static IServiceCollection AgregarClienteGrpcPermisos(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:PermisosUrl")
    {
        var grpcUrl = ObtenerUrlDesdeConfiguracion(configuration, configKey);
        return services.AgregarClienteGrpcPermisos(grpcUrl);
    }

    /// <summary>
    /// Registra el cliente gRPC de Descargas de Reportes.
    /// Usado por Ventas para generar nombres de archivo y registrar descargas en la tabla DescargasReportes.
    /// </summary>
    /// <param name="services">Colecci?n de servicios.</param>
    /// <param name="configuration">Configuraci?n de la aplicaci?n.</param>
    /// <param name="configKey">Clave de configuraci?n (default: "gRPC:ReportesUrl").</param>
    /// <returns>IServiceCollection para encadenamiento.</returns>
    public static IServiceCollection AgregarClienteGrpcDescargas(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:ReportesUrl")
    {
        var grpcUrl = configuration[configKey];
        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            return services;
        }

        HabilitarHttp2SinTlsSiEsNecesario(grpcUrl);

        services.AddGrpcClient<DescargasGrpc.DescargasGrpcClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            ConfigurarCanalGrpc(options, grpcUrl, TimeSpan.FromSeconds(10));
        });

        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Ventas para resumen de incentivos (exportación).
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="grpcUrl">URL base gRPC de Ventas (ej. https://127.0.0.1:5008).</param>
    /// <returns>IServiceCollection para encadenamiento.</returns>
    public static IServiceCollection AgregarClienteGrpcVentasIncentivosReporte(
        this IServiceCollection services,
        string grpcUrl)
    {
        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new ArgumentNullException(nameof(grpcUrl),
                "La URL del servicio gRPC de Ventas (incentivos) es requerida");
        }

        HabilitarHttp2SinTlsSiEsNecesario(grpcUrl);

        services.AddGrpcClient<global::SaludSa.Compartido.Grpc.VentasIncentivosReporte.VentasIncentivosReporte.VentasIncentivosReporteClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            options.MaxReceiveMessageSize = 16 * 1024 * 1024;
            ConfigurarCanalGrpc(options, grpcUrl, TimeSpan.FromMinutes(3));
        });

        services.AddScoped<IVentasIncentivosReporteGrpcClient, VentasIncentivosReporteGrpcClient>();
        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de Ventas para incentivos por puntos (exportación desde Reportes).
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="grpcUrl">URL base gRPC de Ventas (la misma que <c>AgregarClienteGrpcVentasIncentivosReporte(string)</c>).</param>
    /// <returns>IServiceCollection para encadenamiento.</returns>
    public static IServiceCollection AgregarClienteGrpcVentasIncentivosPuntos(
        this IServiceCollection services,
        string grpcUrl)
    {
        if (string.IsNullOrWhiteSpace(grpcUrl))
        {
            throw new ArgumentNullException(nameof(grpcUrl),
                "La URL del servicio gRPC de Ventas es requerida");
        }

        HabilitarHttp2SinTlsSiEsNecesario(grpcUrl);

        services.AddGrpcClient<global::SaludSa.Compartido.Grpc.VentasIncentivosPuntos.VentasIncentivosPuntos.VentasIncentivosPuntosClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        })
        .ConfigureChannel(options =>
        {
            options.MaxReceiveMessageSize = 16 * 1024 * 1024;
            ConfigurarCanalGrpc(options, grpcUrl, TimeSpan.FromMinutes(3));
        });

        services.AddScoped<IVentasIncentivosPuntosGrpcClient, VentasIncentivosPuntosGrpcClient>();
        return services;
    }

    /// <summary>
    /// Registra el cliente gRPC de incentivos por puntos desde configuración (<c>gRPC:VentasUrl</c> por defecto).
    /// </summary>
    public static IServiceCollection AgregarClienteGrpcVentasIncentivosPuntos(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:VentasUrl")
    {
        var grpcUrl = ObtenerUrlDesdeConfiguracion(configuration, configKey);
        return services.AgregarClienteGrpcVentasIncentivosPuntos(grpcUrl);
    }

    /// <summary>
    /// Registra el cliente gRPC de Ventas (incentivos) desde configuración (<c>gRPC:VentasUrl</c> por defecto).
    /// </summary>
    public static IServiceCollection AgregarClienteGrpcVentasIncentivosReporte(
        this IServiceCollection services,
        IConfiguration configuration,
        string configKey = "gRPC:VentasUrl")
    {
        var grpcUrl = ObtenerUrlDesdeConfiguracion(configuration, configKey);
        return services.AgregarClienteGrpcVentasIncentivosReporte(grpcUrl);
    }
}

