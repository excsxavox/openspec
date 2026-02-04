namespace SaludSa.Compartido.Dominio.Entidades;

/// <summary>
/// Base reusable para entidades con campos de auditoría estándar.
/// </summary>
public abstract class EntidadAuditable
{
    public bool Activo { get; set; } = true;
    public DateTime? FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public string? UsuarioCreacion { get; set; }
    public string? UsuarioModificacion { get; set; }
    public string? UsuarioEliminacion { get; set; }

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

