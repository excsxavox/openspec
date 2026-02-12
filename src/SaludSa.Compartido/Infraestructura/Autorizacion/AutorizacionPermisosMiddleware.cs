using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Grpc.Clientes;

namespace SaludSa.Compartido.Infraestructura.Autorizacion;

/// <summary>
/// Middleware para validar permisos de acceso a APIs
/// Se ejecuta después de AutenticacionJwtMiddleware
/// </summary>
public class AutorizacionPermisosMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILoggerPort _logger;
    private readonly AutorizacionPermisosOptions _opciones;

    /// <summary>
    /// Constructor del middleware
    /// </summary>
    public AutorizacionPermisosMiddleware(
        RequestDelegate next,
        ILoggerPort logger,
        IOptions<AutorizacionPermisosOptions> opciones)
    {
        _next = next;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _opciones = opciones?.Value ?? throw new ArgumentNullException(nameof(opciones));
    }

    /// <summary>
    /// Invoca el middleware
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLower() ?? "";
        var metodoHttp = context.Request.Method;
        
        // Si el middleware está deshabilitado, continuar sin validar
        if (!_opciones.Habilitado)
        {
            await _next(context);
            return;
        }

        // Rutas que NO requieren validación de permisos
        var esRutaPublica = EsRutaPublica(path);
        
        if (esRutaPublica)
        {
            await _next(context);
            return;
        }

        // Verificar que el usuario esté autenticado (debe haber pasado por AutenticacionJwtMiddleware)
        var isAuthenticated = context.User?.Identity?.IsAuthenticated == true;
        
        if (!isAuthenticated)
        {
            // Si no está autenticado, el AutenticacionJwtMiddleware ya debería haber manejado esto
            // Pero por seguridad, retornamos 401
            context.Response.StatusCode = 401;
            await ResponderNoAutorizadoAsync(
                context,
                "Usuario no autenticado",
                "NO_AUTENTICADO");
            return;
        }

        try
        {
            // Extraer token del header Authorization
            var token = ExtraerToken(context);
            
            if (string.IsNullOrWhiteSpace(token))
            {
                context.Response.StatusCode = 401;
                await ResponderNoAutorizadoAsync(
                    context,
                    "Token de autenticación requerido",
                    "TOKEN_REQUERIDO");
                return;
            }

            var rutaApi = context.Request.Path.Value ?? "";

            // Obtener cliente gRPC de Autenticacion API
            var clienteAutenticacion = context.RequestServices.GetRequiredService<SaludSa.Compartido.Grpc.Clientes.AutenticacionGrpcClient>();

            // Validar acceso completo (token + sesión + permisos) llamando solo a Autenticacion API
            var resultado = await clienteAutenticacion.ValidarAccesoAsync(
                token,
                rutaApi,
                metodoHttp,
                context.RequestAborted);

            if (!resultado.Permitido)
            {
                var idUsuarioLog = resultado.IdUsuario?.ToString() ?? "desconocido";
                _logger.Warning(
                    $"Acceso denegado para usuario {idUsuarioLog} a ruta {rutaApi}",
                    new Dictionary<string, string>
                    {
                        { "IdUsuario", idUsuarioLog },
                        { "RutaApi", rutaApi },
                        { "MetodoHttp", metodoHttp },
                        { "Mensaje", resultado.Mensaje ?? "Sin permiso" },
                        { "CodigoError", resultado.CodigoError }
                    });

                // Determinar código de estado según el tipo de error
                var statusCode = resultado.CodigoError switch
                {
                    "TOKEN_INVALIDO" => 401,
                    "SESION_INACTIVA" => 401,
                    "PERMISO_DENEGADO" => 403,
                    _ => 403
                };

                context.Response.StatusCode = statusCode;
                await ResponderNoAutorizadoAsync(
                    context,
                    resultado.Mensaje ?? "No tiene permiso para acceder a este recurso",
                    resultado.CodigoError);
                return;
            }

            // Permiso válido, continuar con la petición
            await _next(context);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.Warning(
                $"Error al extraer ID de usuario del token en petición a: {path}",
                new Dictionary<string, string>
                {
                    { "Excepcion", ex.Message },
                    { "Path", path }
                });
            context.Response.StatusCode = 401;
            await ResponderNoAutorizadoAsync(
                context,
                "Token inválido o usuario no identificado",
                "TOKEN_INVALIDO");
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al validar permisos para petición {context.Request.Method} a: {path}",
                ex);

            // En caso de error, por seguridad denegamos el acceso
            // (podría cambiarse a permitir si se prefiere fallar abierto)
            context.Response.StatusCode = 500;
            await ResponderNoAutorizadoAsync(
                context,
                "Error interno al validar permisos",
                "ERROR_VALIDACION");
        }
    }

    /// <summary>
    /// Verifica si una ruta es pública (no requiere validación de permisos)
    /// </summary>
    private bool EsRutaPublica(string path)
    {
        if (EsRutaRaiz(path))
            return true;
        if (EsRutaPublicaPorDefecto(path))
            return true;
        if (EsRutaPublicaConfigurada(path))
            return true;
        if (EsRutaGrpc(path))
            return true;
        return false;
    }

    private static bool EsRutaRaiz(string path)
    {
        return path == "/" || path == "";
    }

    private static bool EsRutaPublicaPorDefecto(string path)
    {
        var rutasPublicasPorDefecto = new[]
        {
            "/health",
            "/salud",
            "/swagger",
            "/index.html",
            "/swagger.json",
            "/_framework",
            "/_vs"
        };
        return rutasPublicasPorDefecto.Any(ruta => path.StartsWith(ruta, StringComparison.OrdinalIgnoreCase));
    }

    private bool EsRutaPublicaConfigurada(string path)
    {
        var rutasConfiguradas = _opciones.RutasPublicas ?? new List<string>();
        foreach (var rutaPublica in rutasConfiguradas)
        {
            if (rutaPublica == "/" && (path == "/" || path == ""))
                return true;
            if (rutaPublica != "/" && path.StartsWith(rutaPublica, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Rutas gRPC (comunicación inter-servicio)
        var partes = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        
        if (partes.Length > 0)
        {
            var primeraParte = partes[0];
            var contienePunto = primeraParte.Contains('.');
            
            if (contienePunto)
            {
                return true;
            }
        }

        return false;
    }

    private static bool EsRutaGrpc(string path)
    {
        var partes = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return partes.Length > 0 && partes[0].Contains('.');
    }

    /// <summary>
    /// Extrae el token JWT del header Authorization
    /// </summary>
    private static string? ExtraerToken(HttpContext context)
    {
        var authorization = context.Request.Headers.Authorization.FirstOrDefault();

        if (string.IsNullOrEmpty(authorization))
        {
            return null;
        }

        // Formato esperado: "Bearer <token>"
        if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return authorization.Substring("Bearer ".Length).Trim();
        }

        return null;
    }

    /// <summary>
    /// Responde con error de autorización
    /// </summary>
    private static Task ResponderNoAutorizadoAsync(
        HttpContext context,
        string mensaje,
        string codigo)
    {
        return context.Response.WriteAsJsonAsync(RespuestaApi.Error(
            403,
            mensaje,
            new List<string> { codigo, context.TraceIdentifier }));
    }
}

/// <summary>
/// Extensiones para registrar el middleware de autorización de permisos
/// </summary>
public static class AutorizacionPermisosMiddlewareExtensions
{
    /// <summary>
    /// Agrega el middleware de autorización de permisos al pipeline de ASP.NET Core
    /// </summary>
    /// <param name="app">Application builder</param>
    /// <param name="configureOptions">Acción para configurar opciones (opcional)</param>
    /// <returns>Application builder para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En Program.cs, después de UseAutenticacionJwt
    /// app.UseAutenticacionJwt();
    /// app.UseAutorizacionPermisos(options =>
    /// {
    ///     options.RutasPublicas.Add("/api/publico/v1/endpoint");
    /// });
    /// </code>
    /// </example>
    public static IApplicationBuilder UseAutorizacionPermisos(
        this IApplicationBuilder app,
        Action<AutorizacionPermisosOptions>? configureOptions = null)
    {
        // Configurar opciones si se proporcionan
        if (configureOptions != null)
        {
            var opciones = new AutorizacionPermisosOptions();
            configureOptions(opciones);
            
            // Actualizar opciones registradas en DI
            var opcionesRegistradas = app.ApplicationServices.GetService<IOptions<AutorizacionPermisosOptions>>();
            if (opcionesRegistradas != null)
            {
                opcionesRegistradas.Value.RutasPublicas.AddRange(opciones.RutasPublicas);
                opcionesRegistradas.Value.Habilitado = opciones.Habilitado;
            }
        }

        return app.UseMiddleware<AutorizacionPermisosMiddleware>();
    }

    /// <summary>
    /// Configura las opciones de autorización de permisos desde IConfiguration
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="sectionName">Nombre de la sección de configuración (default: "Autorizacion")</param>
    /// <param name="autenticacionGrpcUrlKey">Clave de configuración para la URL del servicio gRPC de autenticación (default: "gRPC:AutenticacionUrl")</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection ConfigurarAutorizacionPermisos(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = "Autorizacion",
        string autenticacionGrpcUrlKey = "gRPC:AutenticacionUrl")
    {
        var seccion = configuration.GetSection(sectionName);
        
        services.Configure<AutorizacionPermisosOptions>(seccion);

        // Registrar cliente gRPC de Autenticacion API
        var autenticacionGrpcUrl = configuration[autenticacionGrpcUrlKey]
            ?? throw new InvalidOperationException(
                $"La configuración '{autenticacionGrpcUrlKey}' no está definida. " +
                $"Agrega la sección: {{ \"gRPC\": {{ \"AutenticacionUrl\": \"http://localhost:5001\" }} }}");

        var isHttps = autenticacionGrpcUrl.StartsWith("https", StringComparison.OrdinalIgnoreCase);
        if (!isHttps)
        {
            AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
        }

        services.AddGrpcClient<SaludSa.Autenticacion.Api.Grpc.AutenticacionGrpc.AutenticacionGrpcClient>(options =>
        {
            options.Address = new Uri(autenticacionGrpcUrl);
        })
        .ConfigureChannel(options =>
        {
            var handler = new System.Net.Http.SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
            };
            options.HttpHandler = handler;
            if (!isHttps)
            {
                options.HttpVersion = new Version(2, 0);
            }
        });

        // Registrar cliente wrapper para Autenticacion API
        services.AddScoped<AutenticacionGrpcClient>();

        return services;
    }
}
