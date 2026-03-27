using System.Text.Json;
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
    /// Invoca el middleware.
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLower() ?? "";

        if (DebeOmitirValidacion(path))
        {
            await InvocarSiguienteConManejoExcepcionesAsync(context);
            return;
        }

        if (!UsuarioEstaAutenticado(context))
        {
            context.Response.StatusCode = 401;
            await ResponderNoAutorizadoAsync(context, 401, "Usuario no autenticado", "NO_AUTENTICADO");
            return;
        }

        var token = await IntentarObtenerTokenAsync(context, path);
        if (token == null)
        {
            return;
        }

        var resultado = await ValidarAccesoGrpcAsync(context, token);
        if (resultado == null)
        {
            return;
        }

        if (!resultado.Permitido)
        {
            await ResponderAccesoDenegadoAsync(context, resultado);
            return;
        }

        await InvocarSiguienteConManejoExcepcionesAsync(context);
    }

    /// <summary>
    /// Indica si la petición debe omitir la validación de permisos (middleware deshabilitado o ruta pública).
    /// </summary>
    private bool DebeOmitirValidacion(string path)
    {
        if (!_opciones.Habilitado)
        {
            return true;
        }
        return EsRutaPublica(path);
    }

    private static bool UsuarioEstaAutenticado(HttpContext context)
    {
        return context.User?.Identity?.IsAuthenticated == true;
    }

    /// <summary>
    /// Intenta extraer el token del header Authorization. Si falla, responde 401 y devuelve null.
    /// </summary>
    private async Task<string?> IntentarObtenerTokenAsync(HttpContext context, string path)
    {
        try
        {
            var t = ExtraerToken(context);
            if (string.IsNullOrWhiteSpace(t))
            {
                context.Response.StatusCode = 401;
                await ResponderNoAutorizadoAsync(context, 401, "Token de autenticación requerido", "TOKEN_REQUERIDO");
                return null;
            }
            return t;
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.Warning(
                $"Error al extraer token en petición a: {path}",
                new Dictionary<string, string> { { "Excepcion", ex.Message }, { "Path", path } });
            context.Response.StatusCode = 401;
            await ResponderNoAutorizadoAsync(context, 401, "Token inválido o usuario no identificado", "TOKEN_INVALIDO");
            return null;
        }
    }

    /// <summary>
    /// Llama al servicio gRPC de autenticación para validar acceso. Si falla la llamada, responde 503 y devuelve null.
    /// </summary>
    private async Task<ResultadoValidacionAcceso?> ValidarAccesoGrpcAsync(HttpContext context, string token)
    {
        try
        {
            var cliente = context.RequestServices.GetRequiredService<AutenticacionGrpcClient>();
            var rutaApi = context.Request.Path.Value ?? "";
            var metodoHttp = context.Request.Method;
            return await cliente.ValidarAccesoAsync(token, rutaApi, metodoHttp, context.RequestAborted);
        }
        catch (Exception ex)
        {
            _logger.Error($"Error al validar permisos para petición {context.Request.Method} a: {context.Request.Path.Value ?? ""}", ex);
            context.Response.StatusCode = 503;
            await ResponderNoAutorizadoAsync(
                context,
                503,
                "Servicio de autenticación no disponible. Error interno al validar permisos.",
                "ERROR_VALIDACION");
            return null;
        }
    }

    /// <summary>
    /// Responde con acceso denegado según el resultado de la validación (401, 403 o 503).
    /// </summary>
    private async Task ResponderAccesoDenegadoAsync(HttpContext context, ResultadoValidacionAcceso resultado)
    {
        var rutaApi = context.Request.Path.Value ?? "";
        var metodoHttp = context.Request.Method;
        var idUsuarioLog = resultado.IdUsuario?.ToString() ?? "desconocido";
        _logger.Warning(
            $"Acceso denegado para usuario {idUsuarioLog} a ruta {rutaApi}",
            new Dictionary<string, string>
            {
                { "IdUsuario", idUsuarioLog },
                { "RutaApi", rutaApi },
                { "MetodoHttp", metodoHttp },
                { "Mensaje", resultado.Mensaje ?? "Sin permiso" },
                { "CodigoError", resultado.CodigoError ?? "" }
            });

        var statusCode = MapearCodigoErrorAHttp(resultado.CodigoError);
        var mensaje = ObtenerMensajeAccesoDenegado(resultado);
        context.Response.StatusCode = statusCode;
        await ResponderNoAutorizadoAsync(context, statusCode, mensaje, resultado.CodigoError ?? "PERMISO_DENEGADO");
    }

    private static int MapearCodigoErrorAHttp(string? codigoError)
    {
        return codigoError switch
        {
            "TOKEN_INVALIDO" => 401,
            "SESION_INACTIVA" => 401,
            "PERMISO_DENEGADO" => 403,
            "ERROR_VALIDACION" => 503,
            "ERROR_INESPERADO" => 503,
            _ => 403
        };
    }

    private static string ObtenerMensajeAccesoDenegado(ResultadoValidacionAcceso resultado)
    {
        return resultado.CodigoError switch
        {
            "ERROR_VALIDACION" => "Servicio de autenticación no disponible. No se pudo validar permisos.",
            "ERROR_INESPERADO" => "Servicio de autenticación no disponible. Error inesperado al validar permisos.",
            _ => resultado.Mensaje ?? "No tiene permiso para acceder a este recurso"
        };
    }

    /// <summary>
    /// Invoca el siguiente middleware/controlador y captura excepciones devolviendo el formato estándar de la API.
    /// </summary>
    private async Task InvocarSiguienteConManejoExcepcionesAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var path = context.Request.Path.Value?.ToLower() ?? string.Empty;
            // gRPC exige marco de respuesta propio; responder JSON rompe al cliente (p. ej. StatusCode.Unknown).
            if (EsRutaGrpc(path))
            {
                throw;
            }

            _logger.Error($"Excepción no controlada en {context.Request.Method} {context.Request.Path}", ex);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json; charset=utf-8";

            var detalle = new List<string> { context.TraceIdentifier, ex.Message, ex.GetType().Name };
            var respuesta = RespuestaApi.Error(
                StatusCodes.Status500InternalServerError,
                ex.Message,
                detalle);

            var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            await context.Response.WriteAsJsonAsync(respuesta, jsonOptions);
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
    /// Responde con error de autorización.
    /// </summary>
    /// <param name="context">Contexto HTTP</param>
    /// <param name="codigoHttp">Código HTTP y código en el cuerpo (401, 403, 503)</param>
    /// <param name="mensaje">Mensaje para el usuario</param>
    /// <param name="codigoError">Código de error (TOKEN_INVALIDO, PERMISO_DENEGADO, etc.)</param>
    private static Task ResponderNoAutorizadoAsync(
        HttpContext context,
        int codigoHttp,
        string mensaje,
        string codigoError)
    {
        return context.Response.WriteAsJsonAsync(RespuestaApi.Error(
            codigoHttp,
            mensaje,
            new List<string> { codigoError, context.TraceIdentifier }));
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
