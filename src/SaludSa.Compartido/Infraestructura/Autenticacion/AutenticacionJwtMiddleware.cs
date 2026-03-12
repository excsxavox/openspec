using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Infraestructura.Autenticacion;

/// <summary>
/// Middleware para validar tokens JWT (JWE) en cada petición.
/// Extrae el token del header Authorization y lo valida usando el puerto IServicioValidacionToken.
/// </summary>
public class AutenticacionJwtMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly AutorizacionPermisosOptions _opcionesAutorizacion;

    public AutenticacionJwtMiddleware(
        RequestDelegate next,
        ILoggerPort loggerEventGrid,
        IOptions<AutorizacionPermisosOptions> opcionesAutorizacion)
    {
        _next = next;
        _loggerEventGrid = loggerEventGrid;
        _opcionesAutorizacion = opcionesAutorizacion?.Value ?? new AutorizacionPermisosOptions();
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

        if (!TryExtraerToken(context, out var token))
        {
            context.Response.StatusCode = 401;
            await ResponderNoAutorizadoAsync(
                context,
                "Token de autenticación requerido",
                "TOKEN_REQUERIDO");
            return;
        }
        
        // Validar token JWE
        var principal = servicioValidacion.ValidarToken(token);

        if (principal == null)
        {
            _loggerEventGrid.Warning(
                $"Token inválido o expirado en petición a: {path}",
                new Dictionary<string, string> { { "Path", path }, { "Method", context.Request.Method } });
            context.Response.StatusCode = 401;
            await ResponderNoAutorizadoAsync(
                context,
                "Token inválido o expirado. Verifique que el token sea válido, no esté expirado y tenga el formato correcto (Bearer <token>).",
                "TOKEN_INVALIDO");
            return;
        }

        // NUEVA VALIDACIÓN: Verificar si el usuario tiene sesión activa
        var resultadoSesion = await ValidarSesionActivaAsync(context, principal, path);
        if (!resultadoSesion)
        {
            return;
        }

        // Asignar el usuario autenticado al contexto
        context.User = principal;
        

        await _next(context);
    }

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

    private static bool TryExtraerToken(HttpContext context, out string token)
    {
        token = ExtraerToken(context) ?? string.Empty;
        return !string.IsNullOrWhiteSpace(token);
    }

    private static Task ResponderNoAutorizadoAsync(
        HttpContext context,
        string mensaje,
        string codigo)
    {
        return context.Response.WriteAsJsonAsync(RespuestaApi.Error(
            401,
            mensaje,
            new List<string> { codigo, context.TraceIdentifier }));
    }

    private async Task<bool> ValidarSesionActivaAsync(HttpContext context, System.Security.Claims.ClaimsPrincipal principal, string path)
    {
        var servicioValidacionSesion = context.RequestServices.GetService<IServicioValidacionSesion>();
        if (servicioValidacionSesion == null)
        {
            _loggerEventGrid.Warning(
                $"IServicioValidacionSesion no está registrado. La validación de sesión es obligatoria.",
                new Dictionary<string, string> { { "Path", path } });
            context.Response.StatusCode = 401;
            await ResponderNoAutorizadoAsync(
                context,
                "Servicio de validación de sesión no configurado",
                "SESION_NO_CONFIGURADA");
            return false;
        }

        try
        {
            var idUsuario = principal.ObtenerIdUsuario();
            var idSesion = principal.ObtenerIdSesion();
            
            _loggerEventGrid.Info(
                $"Validando sesión activa para usuario: {idUsuario}, sesión: {idSesion?.ToString() ?? "null"}",
                new Dictionary<string, string> { { "Path", path }, { "IdUsuario", idUsuario.ToString() } });
            
            var tieneSesionActiva = await servicioValidacionSesion.TieneSesionActivaAsync(idUsuario, idSesion);

            if (tieneSesionActiva)
            {
                return true;
            }

            _loggerEventGrid.Warning(
                $"Sesión inactiva para usuario: {idUsuario} en petición a: {path}",
                new Dictionary<string, string> { { "Path", path }, { "IdUsuario", idUsuario.ToString() }, { "IdSesion", idSesion?.ToString() ?? "null" } });
            context.Response.StatusCode = 401;
            await ResponderNoAutorizadoAsync(
                context,
                "Sesión cerrada o inválida. Por favor, inicie sesión nuevamente.",
                "SESION_INACTIVA");
            return false;
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Warning(
                $"Error al extraer ID de usuario del token en petición a: {path}",
                new Dictionary<string, string> { { "Excepcion", ex.Message }, { "Path", path } });
            context.Response.StatusCode = 401;
            await ResponderNoAutorizadoAsync(context, "Token inválido", "TOKEN_INVALIDO");
            return false;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al validar sesión activa para petición a: {path}", ex);
            // En caso de error, denegar acceso por seguridad
            context.Response.StatusCode = 401;
            await ResponderNoAutorizadoAsync(
                context,
                "Error al validar sesión activa",
                "ERROR_VALIDACION_SESION");
            return false;
        }
    }

    private bool EsRutaPublica(string path)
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

        // Rutas que NO requieren autenticación (hardcodeadas por defecto)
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

        if (rutasPublicas.Any(ruta => path.StartsWith(ruta, StringComparison.OrdinalIgnoreCase)))
            return true;

        // Rutas públicas configuradas en appsettings (Autorizacion:RutasPublicas)
        var rutasConfiguradas = _opcionesAutorizacion.RutasPublicas ?? new List<string>();
        return rutasConfiguradas.Any(ruta =>
            !string.IsNullOrWhiteSpace(ruta) &&
            path.StartsWith(ruta, StringComparison.OrdinalIgnoreCase));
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

