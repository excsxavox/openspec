using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Contexto compartido por todos los handlers del callback OAuth.
/// Contiene toda la información que fluye a través de la cadena.
/// </summary>
public class CallbackContexto
{
    // ==================== ENTRADA ====================
    /// <summary>
    /// Solicitud original del callback
    /// </summary>
    public required DevolucionLlamadaSolicitud Solicitud { get; init; }

    // ==================== DATOS DE SESIÓN ====================
    /// <summary>
    /// Sesión OAuth recuperada de Redis (contiene state, nonce, tipo, etc.)
    /// </summary>
    public SesionOAuth? SesionOAuth { get; set; }

    // ==================== DATOS DE MICROSOFT ====================
    /// <summary>
    /// Token obtenido de Microsoft
    /// </summary>
    public TokenMicrosoftRespuesta? TokenMicrosoft { get; set; }

    /// <summary>
    /// Información del usuario obtenida de Microsoft
    /// </summary>
    public InfoUsuarioMicrosoftRespuesta? InfoUsuarioMicrosoft { get; set; }

    // ==================== DATOS DE USUARIO ====================
    /// <summary>
    /// Hash del correo calculado desde Microsoft
    /// </summary>
    public string? HashCorreoCalculado { get; set; }

    /// <summary>
    /// Usuario obtenido de la base de datos vía gRPC
    /// </summary>
    public UsuarioDto? Usuario { get; set; }

    // ==================== RESULTADO ====================
    /// <summary>
    /// Access token JWT generado
    /// </summary>
    public string? AccessToken { get; set; }

    /// <summary>
    /// Refresh token generado
    /// </summary>
    public string? RefreshToken { get; set; }

    /// <summary>
    /// Lista de errores ocurridos durante el procesamiento
    /// </summary>
    public List<string> Errores { get; init; } = new();

    // ==================== DATOS HTTP ====================
    /// <summary>
    /// IP de origen de la petición HTTP
    /// </summary>
    public string? IpOrigen { get; set; }

    /// <summary>
    /// User-Agent del navegador/cliente
    /// </summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// ID de correlación para trazabilidad (TraceIdentifier de ASP.NET)
    /// </summary>
    public string? CorrelationId { get; set; }

    // ==================== DATOS DE PERSISTENCIA ====================
    /// <summary>
    /// ID de la sesión creada en BD (para vincular RefreshToken)
    /// </summary>
    public Guid? IdSesion { get; set; }

    /// <summary>
    /// ID del RefreshToken creado en BD (para vincularlo con sesión)
    /// </summary>
    public Guid? IdRefreshToken { get; set; }

    // ==================== HELPERS ====================
    /// <summary>
    /// Indica si el contexto tiene errores
    /// </summary>
    public bool TieneErrores => Errores.Any();

    /// <summary>
    /// Agrega un error al contexto
    /// </summary>
    public void AgregarError(string error)
    {
        Errores.Add(error);
    }
}
