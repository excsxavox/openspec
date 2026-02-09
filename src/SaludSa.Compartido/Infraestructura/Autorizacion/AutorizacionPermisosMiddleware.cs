using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;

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
        if (EsRutaPublica(path))
        {
            await _next(context);
            return;
        }

        // Verificar que el usuario esté autenticado (debe haber pasado por AutenticacionJwtMiddleware)
        if (context.User?.Identity?.IsAuthenticated != true)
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
            // Extraer IdUsuario del token
            var idUsuario = context.User.ObtenerIdUsuario();
            var rutaApi = context.Request.Path.Value ?? "";

            // Obtener servicio de validación de permisos
            var servicioValidacion = context.RequestServices.GetRequiredService<ServicioValidacionPermisosCompartido>();

            // Validar permiso
            var resultado = await servicioValidacion.ValidarPermisoAsync(
                idUsuario,
                rutaApi,
                metodoHttp,
                context.RequestAborted);

            if (!resultado.Permitido)
            {
                _logger.Warning(
                    $"Acceso denegado para usuario {idUsuario} a ruta {rutaApi}",
                    new Dictionary<string, string>
                    {
                        { "IdUsuario", idUsuario.ToString() },
                        { "RutaApi", rutaApi },
                        { "MetodoHttp", metodoHttp },
                        { "Mensaje", resultado.Mensaje ?? "Sin permiso" }
                    });

                context.Response.StatusCode = 403;
                await ResponderNoAutorizadoAsync(
                    context,
                    resultado.Mensaje ?? "No tiene permiso para acceder a este recurso",
                    "PERMISO_DENEGADO");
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
        // Rutas que siempre son públicas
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

        if (rutasPublicasPorDefecto.Any(ruta => path.StartsWith(ruta, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        // Rutas públicas configuradas
        var rutasConfiguradas = _opciones.RutasPublicas ?? new List<string>();
        
        foreach (var rutaPublica in rutasConfiguradas)
        {
            // Si la ruta pública es exactamente "/", solo hacer match con "/" exactamente
            if (rutaPublica == "/")
            {
                if (path == "/" || path == "")
                {
                    return true;
                }
            }
            else
            {
                // Para otras rutas, usar StartsWith
                if (path.StartsWith(rutaPublica, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        // Rutas gRPC (comunicación inter-servicio)
        var partes = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length > 0 && partes[0].Contains('.'))
        {
            return true;
        }

        return false;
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
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection ConfigurarAutorizacionPermisos(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = "Autorizacion")
    {
        var seccion = configuration.GetSection(sectionName);
        
        services.Configure<AutorizacionPermisosOptions>(seccion);

        // Registrar servicios necesarios
        services.AddScoped<IServicioNormalizacionRutas, ServicioNormalizacionRutas>();
        services.AddScoped<ServicioValidacionPermisosCompartido>();

        return services;
    }
}
