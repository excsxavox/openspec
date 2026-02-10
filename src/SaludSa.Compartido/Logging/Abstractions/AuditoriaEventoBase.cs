namespace SaludSa.Compartido.Logging.Abstractions;

/// <summary>
/// Clase base para todos los eventos de auditoría.
/// Contiene los campos comunes que todos los eventos de auditoría deben tener.
/// </summary>
public abstract class AuditoriaEventoBase
{
    /// <summary>
    /// Identificador de correlación para rastrear eventos relacionados en una misma operación
    /// </summary>
    public string CorrelacionId { get; set; } = default!;
    
    /// <summary>
    /// Nombre del servicio que genera el evento
    /// </summary>
    public string ServicioOrigen { get; set; } = default!;
    
    /// <summary>
    /// Usuario que ejecutó la acción que generó el evento
    /// </summary>
    public string? Usuario { get; set; }
    
    /// <summary>
    /// Dirección IP del cliente que realizó la solicitud
    /// </summary>
    public string? IpCliente { get; set; }

    /// <summary>
    /// Id de compañía (IdTenant de CompaniaNegocio) del token; identifica el sponsor/empresa del usuario. Equivale conceptualmente a IdSponsor en contexto Affinity.
    /// </summary>
    public Guid? IdCompania { get; set; }

    /// <summary>
    /// Nombre del perfil activo del usuario que ejecutó la acción (obtenido vía gRPC Perfil).
    /// </summary>
    public string? Perfil { get; set; }
    
    /// <summary>
    /// Fecha y hora en que se generó el evento (UTC)
    /// </summary>
    public DateTime FechaEvento { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Tipo de evento de auditoría (ej: auditoria.cambio.critico, auditoria.api.externa, auditoria.autenticacion, etc.)
    /// </summary>
    public string TipoEvento { get; set; } = default!;
}

