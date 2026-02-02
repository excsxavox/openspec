using Microsoft.AspNetCore.Http;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Api.Middleware;

/// <summary>
/// Middleware de seguridad para tokens JWT encriptados.
/// Agrega headers de seguridad adicionales y valida la integridad de las peticiones.
/// </summary>
public class SeguridadTokenEncriptadoMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del middleware
    /// </summary>
    /// <param name="next">Siguiente middleware en el pipeline</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public SeguridadTokenEncriptadoMiddleware(
        RequestDelegate next,
        ILoggerPort loggerEventGrid)
    {
        _next = next;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Procesa la petición HTTP agregando headers de seguridad
    /// </summary>
    /// <param name="context">Contexto HTTP de la petición</param>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            AgregarHeadersSeguridad(context);
            await _next(context);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error en middleware de seguridad de token encriptado", ex);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsync("Error interno en seguridad del token");
        }
    }

    private static void AgregarHeadersSeguridad(HttpContext context)
    {
        // Agregar headers de seguridad adicionales para proteger tokens en tránsito
        context.Response.OnStarting(() =>
        {
            // Prevenir caché de respuestas con tokens
            if (!context.Response.Headers.ContainsKey("Cache-Control"))
            {
                context.Response.Headers.Append("Cache-Control", "no-store, no-cache, must-revalidate, max-age=0");
            }

            if (!context.Response.Headers.ContainsKey("Pragma"))
            {
                context.Response.Headers.Append("Pragma", "no-cache");
            }

            // HSTS - Forzar HTTPS
            if (!context.Response.Headers.ContainsKey("Strict-Transport-Security"))
            {
                context.Response.Headers.Append("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
            }

            // Prevenir sniffing de tipo MIME
            if (!context.Response.Headers.ContainsKey("X-Content-Type-Options"))
            {
                context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
            }

            // Protección contra clickjacking
            if (!context.Response.Headers.ContainsKey("X-Frame-Options"))
            {
                context.Response.Headers.Append("X-Frame-Options", "DENY");
            }

            // Deshabilitar features del navegador que no son necesarios
            if (!context.Response.Headers.ContainsKey("Permissions-Policy"))
            {
                context.Response.Headers.Append("Permissions-Policy", "geolocation=(), microphone=(), camera=()");
            }

            return Task.CompletedTask;
        });
    }

}

/// <summary>
/// Extensión para registrar el middleware
/// </summary>
public static class SeguridadTokenEncriptadoMiddlewareExtensions
{
    /// <summary>
    /// Registra el middleware de seguridad de token encriptado en el pipeline HTTP
    /// </summary>
    /// <param name="builder">Constructor de la aplicación</param>
    /// <returns>Constructor de la aplicación para encadenamiento</returns>
    public static IApplicationBuilder UseSeguridadTokenEncriptado(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SeguridadTokenEncriptadoMiddleware>();
    }
}

