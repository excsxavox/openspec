namespace SaludSa.Compartido.Dominio.Entidades;

/// <summary>
/// Base reusable para entidades con campos de auditoría estándar.
/// </summary>
public abstract class EntidadAuditable
{
    public bool Activo { get; protected set; } = true;
    public DateTime FechaCreacion { get; protected set; }
    public DateTime FechaModificacion { get; protected set; }
    public DateTime? FechaEliminacion { get; protected set; }
    public string UsuarioCreacion { get; protected set; } = string.Empty;
    public string UsuarioModificacion { get; protected set; } = string.Empty;
    public string? UsuarioEliminacion { get; protected set; }

    /// <summary>
    /// Constructor protegido para inicializar propiedades no-nullable con valores por defecto
    /// </summary>
    protected EntidadAuditable()
    {
        UsuarioCreacion = string.Empty;
        UsuarioModificacion = string.Empty;
    }

    /// <summary>
    /// Marca la entidad como creada con la información de auditoría proporcionada
    /// </summary>
    public void MarcarCreacion(string usuarioAuditoria)
    {
        var usuario = string.IsNullOrWhiteSpace(usuarioAuditoria) ? "sistema" : usuarioAuditoria;
        FechaCreacion = DateTime.UtcNow;
        FechaModificacion = FechaCreacion;
        UsuarioCreacion = usuario;
        UsuarioModificacion = usuario;
        Activo = true;
    }

    /// <summary>
    /// Marca la entidad como modificada con la información de auditoría proporcionada
    /// </summary>
    public void MarcarModificacion(string usuarioAuditoria)
    {
        UsuarioModificacion = string.IsNullOrWhiteSpace(usuarioAuditoria) ? UsuarioModificacion : usuarioAuditoria;
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Marca la entidad como eliminada (soft delete) con la información de auditoría proporcionada
    /// </summary>
    public void MarcarEliminacion(string usuarioAuditoria)
    {
        Activo = false;
        FechaEliminacion = DateTime.UtcNow;
        UsuarioEliminacion = string.IsNullOrWhiteSpace(usuarioAuditoria) ? UsuarioEliminacion : usuarioAuditoria;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva la entidad sin marcarla como eliminada (solo establece Activo = false)
    /// </summary>
    public void Desactivar(string usuarioAuditoria)
    {
        Activo = false;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Reactiva la entidad que fue eliminada (soft delete), limpiando los campos de eliminación
    /// </summary>
    public void MarcarReactivacion(string usuarioAuditoria)
    {
        Activo = true;
        FechaEliminacion = null;
        UsuarioEliminacion = null;
        MarcarModificacion(usuarioAuditoria);
    }
}