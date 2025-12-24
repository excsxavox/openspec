using System.Security.Claims;

namespace SaludSa.Compartido.Aplicacion.Extensiones;

/// <summary>
/// Extensiones para extraer información de los claims del usuario autenticado
/// </summary>
public static class ClaimsExtensions
{
    private const string ClaimIdUsuario = "sub";
    private const string ClaimCorreo = "email";
    private const string ClaimIdEmpresa = "id_empresa";
    private const string ClaimNombreCompleto = "name";
    private const string ClaimTipoUsuario = "tipo_usuario";
    private const string ClaimIdSesion = "id_sesion";

    /// <summary>
    /// Obtiene el ID del usuario desde los claims del token JWT
    /// </summary>
    public static Guid ObtenerIdUsuario(this ClaimsPrincipal user)
    {
        // Log de todos los claims para debugging
        var allClaims = user.Claims.Select(c => $"{c.Type}={c.Value}").ToList();
        System.Diagnostics.Debug.WriteLine($"[ClaimsExtensions] Total claims: {allClaims.Count}");
        System.Diagnostics.Debug.WriteLine($"[ClaimsExtensions] Claims: {string.Join(", ", allClaims)}");
        Console.WriteLine($"[ClaimsExtensions] Claims: {string.Join(", ", allClaims)}");
        
        var claim = user.FindFirst(ClaimIdUsuario) 
            ?? user.FindFirst(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException($"No se encontró el ID de usuario en el token. Claims disponibles: {string.Join(", ", allClaims)}");

        if (!Guid.TryParse(claim.Value, out var idUsuario))
        {
            throw new UnauthorizedAccessException("El ID de usuario en el token no es válido");
        }

        return idUsuario;
    }

    /// <summary>
    /// Obtiene el correo electrónico del usuario desde los claims
    /// </summary>
    public static string ObtenerCorreo(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimCorreo) 
            ?? user.FindFirst(ClaimTypes.Email)
            ?? throw new UnauthorizedAccessException("No se encontró el correo en el token");

        return claim.Value;
    }

    /// <summary>
    /// Obtiene el ID de la empresa del usuario (puede ser null)
    /// </summary>
    public static Guid? ObtenerIdEmpresa(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimIdEmpresa);
        
        if (claim == null || string.IsNullOrEmpty(claim.Value))
        {
            return null;
        }

        return Guid.TryParse(claim.Value, out var idEmpresa) ? idEmpresa : null;
    }

    /// <summary>
    /// Obtiene el nombre completo del usuario
    /// </summary>
    public static string ObtenerNombreCompleto(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimNombreCompleto) 
            ?? user.FindFirst(ClaimTypes.Name);

        return claim?.Value ?? string.Empty;
    }

    /// <summary>
    /// Obtiene el tipo de usuario (INTERNO/EXTERNO)
    /// </summary>
    public static string? ObtenerTipoUsuario(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimTipoUsuario);
        return claim?.Value;
    }

    /// <summary>
    /// Obtiene el ID de sesión desde los claims del token JWT
    /// </summary>
    public static Guid? ObtenerIdSesion(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimIdSesion);
        
        if (claim == null || string.IsNullOrWhiteSpace(claim.Value))
        {
            return null;
        }

        if (Guid.TryParse(claim.Value, out var idSesion))
        {
            return idSesion;
        }

        return null;
    }

    /// <summary>
    /// Verifica si el usuario está autenticado y tiene un ID válido
    /// </summary>
    public static bool EstaAutenticado(this ClaimsPrincipal user)
    {
        try
        {
            _ = user.ObtenerIdUsuario();
            return true;
        }
        catch
        {
            return false;
        }
    }
}

