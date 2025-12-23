using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Compartido.Infraestructura.Autenticacion;

/// <summary>
/// Middleware para validar tokens JWT (JWE) en cada petición.
/// Extrae el token del header Authorization y lo valida usando el puerto IServicioValidacionToken.
/// </summary>
public class AutenticacionJwtMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AutenticacionJwtMiddleware> _logger;

    public AutenticacionJwtMiddleware(
        RequestDelegate next,
        ILogger<AutenticacionJwtMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IServicioValidacionToken servicioValidacion)
    {
        var path = context.Request.Path.Value?.ToLower() ?? "";

        Console.WriteLine($"[Middleware] Procesando petición: {path}");

        // Rutas que NO requieren autenticación
        if (EsRutaPublica(path))
        {
            Console.WriteLine($"[Middleware] Ruta pública, omitiendo validación: {path}");
            await _next(context);
            return;
        }

        // Extraer token del header Authorization
        var token = ExtraerToken(context);

        Console.WriteLine($"[Middleware] Token extraído: {(string.IsNullOrEmpty(token) ? "VACÍO" : $"{token.Substring(0, Math.Min(50, token.Length))}...")}");

        if (string.IsNullOrEmpty(token))
        {
            _logger.LogWarning("Token no proporcionado en la petición a: {Path}", path);
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new
            {
                mensaje = "Token de autenticación requerido",
                codigoError = "TOKEN_REQUERIDO"
            });
            return;
        }

        Console.WriteLine("[Middleware] Llamando a servicioValidacion.ValidarToken...");
        
        // Validar token JWE
        var principal = servicioValidacion.ValidarToken(token);

        Console.WriteLine($"[Middleware] Principal después de validar: {(principal == null ? "NULL" : "OK")}");

        if (principal == null)
        {
            _logger.LogWarning("Token inválido o expirado en petición a: {Path}", path);
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new
            {
                mensaje = "Token inválido o expirado",
                codigoError = "TOKEN_INVALIDO"
            });
            return;
        }

        // Log de claims extraídos
        var claimsList = principal.Claims.ToList();
        Console.WriteLine($"[Middleware] Claims extraídos del principal: {claimsList.Count}");
        foreach (var claim in claimsList)
        {
            Console.WriteLine($"[Middleware]   - {claim.Type} = {claim.Value}");
        }
        
        _logger.LogDebug("Claims extraídos del token: {Claims}", 
            string.Join(", ", principal.Claims.Select(c => $"{c.Type}={c.Value}")));

        // Asignar el usuario autenticado al contexto
        context.User = principal;

        Console.WriteLine($"[Middleware] context.User asignado. Claims en context.User: {context.User.Claims.Count()}");
        
        _logger.LogDebug("Usuario autenticado: {UserId}", 
            principal.FindFirst("sub")?.Value ?? "desconocido");

        await _next(context);
    }

    private static string? ExtraerToken(HttpContext context)
    {
        var authorization = context.Request.Headers["Authorization"].FirstOrDefault();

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

    private static bool EsRutaPublica(string path)
    {
        // Caso especial: raíz exacta
        if (path == "/")
        {
            Console.WriteLine($"[EsRutaPublica] Match exacto: '{path}' es la raíz");
            return true;
        }

        // Rutas que NO requieren autenticación
        var rutasPublicas = new[]
        {
            "/health",
            "/salud",
            "/swagger",
            "/index.html",        // Swagger UI cuando RoutePrefix = string.Empty
            "/swagger.json",      // Swagger JSON
            "/_framework",
            "/_vs",
            "/api/v1/autenticacion/validar-correo",
            "/api/v1/autenticacion/callback",
            "/api/v1/autenticacion/refrescar-token",
            "/api/v1/autenticacion/health"
        };

        foreach (var ruta in rutasPublicas)
        {
            if (path.StartsWith(ruta, StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine($"[EsRutaPublica] Match encontrado: '{path}' inicia con '{ruta}'");
                return true;
            }
        }
        
        Console.WriteLine($"[EsRutaPublica] No match: '{path}' NO es ruta pública");
        return false;
    }
}

/// <summary>
/// Extensiones para registrar el middleware de autenticación JWT
/// </summary>
public static class AutenticacionJwtMiddlewareExtensions
{
    /// <summary>
    /// Agrega el middleware de autenticación JWT al pipeline de ASP.NET Core.
    /// </summary>
    public static IApplicationBuilder UseAutenticacionJwt(this IApplicationBuilder app)
    {
        return app.UseMiddleware<AutenticacionJwtMiddleware>();
    }
}

