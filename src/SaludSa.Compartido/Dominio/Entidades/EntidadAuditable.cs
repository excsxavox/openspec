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

    protected void MarcarCreacion(string usuarioAuditoria)
    {
        var usuario = string.IsNullOrWhiteSpace(usuarioAuditoria) ? "sistema" : usuarioAuditoria;
        FechaCreacion = DateTime.UtcNow;
        FechaModificacion = FechaCreacion;
        UsuarioCreacion = usuario;
        UsuarioModificacion = usuario;
        Activo = true;
    }

    protected void MarcarModificacion(string usuarioAuditoria)
    {
        UsuarioModificacion = string.IsNullOrWhiteSpace(usuarioAuditoria) ? UsuarioModificacion : usuarioAuditoria;
        FechaModificacion = DateTime.UtcNow;
    }

    protected void MarcarEliminacion(string usuarioAuditoria)
    {
        Activo = false;
        FechaEliminacion = DateTime.UtcNow;
        UsuarioEliminacion = string.IsNullOrWhiteSpace(usuarioAuditoria) ? UsuarioEliminacion : usuarioAuditoria;
        MarcarModificacion(usuarioAuditoria);
    }

    protected void MarcarReactivacion(string usuarioAuditoria)
    {
        Activo = true;
        FechaEliminacion = null;
        UsuarioEliminacion = null;
        MarcarModificacion(usuarioAuditoria);
    }
}