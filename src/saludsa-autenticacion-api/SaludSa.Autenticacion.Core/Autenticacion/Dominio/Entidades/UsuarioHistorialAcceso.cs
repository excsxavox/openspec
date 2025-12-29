namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

/// <summary>
/// Entidad que representa un evento de acceso/auditoría de usuario
/// </summary>
public class UsuarioHistorialAcceso
{
    public Guid IdHistorialAcceso { get; set; }
    public Guid? IdUsuario { get; set; } // Nullable si no está autenticado
    public string TipoEvento { get; set; } = string.Empty; // "LOGIN_SUCCESS", "LOGIN_FAILED", etc.
    public string? Descripcion { get; set; }
    public string IpOrigen { get; set; } = string.Empty;
    public string? Pais { get; set; } // Geolocalización (opcional)
    public string? Ciudad { get; set; } // Geolocalización (opcional)
    public string UserAgent { get; set; } = string.Empty;
    public string UserAgentHash { get; set; } = string.Empty; // SHA-256
    public DateTime FechaEvento { get; set; }
    public string ResultadoEvento { get; set; } = string.Empty; // "EXITOSO", "FALLIDO", "BLOQUEADO"
    public string NivelRiesgo { get; set; } = string.Empty; // "BAJO", "MEDIO", "ALTO", "CRITICO"
    public string? DetallesAdicionales { get; set; } // JSON
    public string? CorrelationId { get; set; } // Trazabilidad distribuida
    public int? CodigoRespuesta { get; set; } // HTTP status code
    public int? TiempoEjecucion { get; set; } // Milisegundos
}

