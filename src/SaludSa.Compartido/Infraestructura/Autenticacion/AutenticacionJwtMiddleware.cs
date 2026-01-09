using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;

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

        // Rutas que NO requieren autenticación
        if (EsRutaPublica(path))
        {
            await _next(context);
            return;
        }

        // Extraer token del header Authorization
        var token = ExtraerToken(context);

        if (string.IsNullOrEmpty(token))
        {
            var pathWarning = path;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Token no proporcionado en la petición a: {Path}", pathWarning);
            }
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(RespuestaApi.Error(
                401,
                "Token de autenticación requerido",
                new List<string> { "TOKEN_REQUERIDO", context.TraceIdentifier }));
            return;
        }
        
        // Validar token JWE
        var principal = servicioValidacion.ValidarToken(token);

        if (principal == null)
        {
            var pathWarning = path;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Token inválido o expirado en petición a: {Path}", pathWarning);
            }
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(RespuestaApi.Error(
                401,
                "Token inválido o expirado. Verifique que el token sea válido, no esté expirado y tenga el formato correcto (Bearer <token>).",
                new List<string> { "TOKEN_INVALIDO", context.TraceIdentifier }));
            return;
        }

        // Log de claims extraídos
        var claimsList = principal.Claims.ToList();
        

        // NUEVA VALIDACIÓN: Verificar si el usuario tiene sesión activa
        var servicioValidacionSesion = context.RequestServices.GetService<IServicioValidacionSesion>();
        if (servicioValidacionSesion != null)
        {
            try
            {
                var idUsuario = principal.ObtenerIdUsuario();
                var idSesion = principal.ObtenerIdSesion(); // Obtener IdSesion del token
                var tieneSesionActiva = await servicioValidacionSesion.TieneSesionActivaAsync(idUsuario, idSesion);
                
                if (!tieneSesionActiva)
                {
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        var pathWarning = path;
                        _logger.LogWarning("Usuario {IdUsuario} con sesión {IdSesion} no tiene sesión activa en petición a: {Path}", idUsuario, idSesion, pathWarning);
                    }
                    context.Response.StatusCode = 401;
                    await context.Response.WriteAsJsonAsync(RespuestaApi.Error(
                        401,
                        "Sesión cerrada o inválida. Por favor, inicie sesión nuevamente.",
                        new List<string> { "SESION_INACTIVA", context.TraceIdentifier }));
                    return;
                }
                
            }
            catch (UnauthorizedAccessException ex)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    var pathWarning = path;
                    _logger.LogWarning(ex, "Error al extraer ID de usuario del token en petición a: {Path}", pathWarning);
                }
                context.Response.StatusCode = 401;
                await context.Response.WriteAsJsonAsync(RespuestaApi.Error(
                    401,
                    "Token inválido",
                    new List<string> { "TOKEN_INVALIDO", context.TraceIdentifier }));
                return;
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    var pathError = path;
                    _logger.LogError(ex, "Error al validar sesión activa para petición a: {Path}", pathError);
                }
                // En caso de error, permitimos continuar para no bloquear la aplicación
                // pero logueamos el error para investigación
            }
        }

        // Asignar el usuario autenticado al contexto
        context.User = principal;
        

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
            return true;
        }

        // Excluir todas las rutas gRPC (formato: /paquete.servicio/método)
        // Las comunicaciones inter-servicio vía gRPC no requieren autenticación JWT
        // Las rutas gRPC tienen el patrón: /package.servicename/methodname
        // Ejemplos: /usuarios.usuariosgrpc/ObtenerPorCorreo, /autenticacion.autenticaciongrpc/ValidarSesion
        var partes = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length > 0 && partes[0].Contains('.'))
        {
            // Es una ruta gRPC - permitir sin autenticación para comunicación inter-servicio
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
            "/autenticacion.autenticaciongrpc", // Servicio gRPC de autenticación (case insensitive)
            "/usuarios.usuariosgrpc",           // Servicio gRPC de usuarios (case insensitive)
            "/menu.menugrpc",                   // Servicio gRPC de menú (case insensitive)
            "/perfil.perfilgrpc",               // Servicio gRPC de perfil (case insensitive)
            // Rutas de autenticación (sin autenticación requerida)
            "/api/autenticacion/v1/validar-correo",
            "/api/autenticacion/v1/callback",
            "/api/autenticacion/v1/refrescar-token",
            "/api/autenticacion/v1/health",
            "/api/autenticacion/v1/salud"
        };

        foreach (var ruta in rutasPublicas)
        {
            if (path.StartsWith(ruta, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        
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

