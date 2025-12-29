namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

/// <summary>
/// Entidad que representa una sesión de usuario autenticado
/// </summary>
public class Sesion
{
    public Guid IdSesion { get; set; }
    public Guid IdUsuario { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaUltimaActividad { get; set; }
    public DateTime FechaExpiracion { get; set; }
    public string IpOrigen { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public string UserAgentHash { get; set; } = string.Empty; // SHA-256
    public bool EstaActiva { get; set; }
    public string? MotivoFinalizacion { get; set; } // "LOGOUT", "TIMEOUT", "SECURITY_EVENT"
    public DateTime? FechaFinalizacion { get; set; }
}

