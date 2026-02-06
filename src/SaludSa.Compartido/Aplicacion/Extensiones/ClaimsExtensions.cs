using System.Security.Claims;

namespace SaludSa.Compartido.Aplicacion.Extensiones;

/// <summary>
/// Extensiones para extraer información de los claims del usuario autenticado
/// </summary>
public static class ClaimsExtensions
{
    private const string ClaimIdUsuario = "sub";
    private const string ClaimCorreo = "email";
    private const string ClaimIdCompania = "id_compania";
    private const string ClaimNombreCompleto = "name";
    private const string ClaimTipoUsuario = "tipo_usuario";
    private const string ClaimIdSesion = "id_sesion";

    /// <summary>
    /// Obtiene el ID del usuario desde los claims del token JWT si está disponible (no lanza excepción).
    /// Útil para auditorías cuando el usuario puede no estar autenticado.
    /// </summary>
    /// <returns>Id del usuario o null si no existe o no es un Guid válido</returns>
    public static Guid? ObtenerIdUsuarioOpcional(this ClaimsPrincipal? user)
    {
        if (user == null)
            return null;

        var claim = user.FindFirst(ClaimIdUsuario)
            ?? user.FindFirst(ClaimTypes.NameIdentifier);

        if (claim == null || string.IsNullOrEmpty(claim.Value))
            return null;

        return Guid.TryParse(claim.Value, out var idUsuario) ? idUsuario : null;
    }

    /// <summary>
    /// Obtiene el ID del usuario desde los claims del token JWT
    /// </summary>
    public static Guid ObtenerIdUsuario(this ClaimsPrincipal user)
    {
        // Log de todos los claims para debugging
        var allClaims = user.Claims.Select(c => $"{c.Type}={c.Value}").ToList();
        System.Diagnostics.Debug.WriteLine($"[ClaimsExtensions] Total claims: {allClaims.Count}");
        System.Diagnostics.Debug.WriteLine($"[ClaimsExtensions] Claims: {string.Join(", ", allClaims)}");
        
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
    /// Obtiene el ID del tenant (relación de negocio) del usuario desde el token JWT (puede ser null).
    /// NOTA: Aunque el método se llama ObtenerIdCompania por compatibilidad, el valor devuelto es IdTenant de CompaniaNegocio,
    /// no IdCompania directo de la tabla Companias. El claim id_compania en el token contiene IdTenant.
    /// </summary>
    /// <returns>IdTenant de CompaniaNegocio si existe en el token, null en caso contrario</returns>
    public static Guid? ObtenerIdCompania(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimIdCompania);
        
        if (claim == null || string.IsNullOrEmpty(claim.Value))
        {
            return null;
        }

        return Guid.TryParse(claim.Value, out var idCompania) ? idCompania : null;
    }

    /// <summary>
    /// Obtiene el ID del tenant (relación de negocio) del usuario desde el token JWT.
    /// Este método es semánticamente más claro que ObtenerIdCompania ya que el valor devuelto es IdTenant.
    /// </summary>
    /// <returns>IdTenant de CompaniaNegocio si existe en el token, null en caso contrario</returns>
    public static Guid? ObtenerIdTenant(this ClaimsPrincipal user)
    {
        return user.ObtenerIdCompania();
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
    /// Obtiene el ID de Affinity del usuario desde los claims del token JWT (puede ser null)
    /// </summary>
    /// <returns>IdAffinity si existe en el token, null en caso contrario</returns>
    public static long? ObtenerIdAffinity(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst("id_affinity");
        
        if (claim == null || string.IsNullOrEmpty(claim.Value))
        {
            return null;
        }

        return long.TryParse(claim.Value, out var idAffinity) ? idAffinity : null;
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

