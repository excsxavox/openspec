using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace SaludSa.Autenticacion.Api.Middleware;

/// <summary>
/// Middleware de seguridad para tokens JWT encriptados.
/// Agrega headers de seguridad adicionales y valida la integridad de las peticiones.
/// </summary>
public class SeguridadTokenEncriptadoMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<SeguridadTokenEncriptadoMiddleware> _logger;

    public SeguridadTokenEncriptadoMiddleware(
        RequestDelegate next,
        ILogger<SeguridadTokenEncriptadoMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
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

        // Validar que las peticiones con tokens vengan por HTTPS en producción
        var authorization = context.Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(authorization))
        {
            var isLocal = context.Request.Host.Host.Contains("localhost") || 
                         context.Request.Host.Host.StartsWith("127.0.0.1");
            
            if (!context.Request.IsHttps && !isLocal)
            {
                _logger.LogWarning(
                    "Token JWT recibido en conexión no segura (HTTP) desde IP: {IP}",
                    context.Connection.RemoteIpAddress);
            }
        }

        await _next(context);
    }
}

/// <summary>
/// Extensión para registrar el middleware
/// </summary>
public static class SeguridadTokenEncriptadoMiddlewareExtensions
{
    public static IApplicationBuilder UseSeguridadTokenEncriptado(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SeguridadTokenEncriptadoMiddleware>();
    }
}

