namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

/// <summary>
/// Entidad que representa un refresh token persistido
/// </summary>
public class RefreshToken
{
    public Guid IdRefreshToken { get; set; }
    public Guid IdUsuario { get; set; }
    public Guid? IdSesion { get; set; } // FK a Sesion (nullable temporalmente)
    public string TokenHash { get; set; } = string.Empty; // SHA-256 del token
    public DateTime FechaEmision { get; set; }
    public DateTime FechaExpiracion { get; set; }
    public bool EstaRevocado { get; set; }
    public DateTime? FechaRevocacion { get; set; }
    public string? MotivoRevocacion { get; set; } // "LOGOUT", "ROTATION", "SECURITY_EVENT"
    public Guid? IdTokenPredecesor { get; set; } // Para rotation de tokens
    public string IpOrigen { get; set; } = string.Empty;
}

