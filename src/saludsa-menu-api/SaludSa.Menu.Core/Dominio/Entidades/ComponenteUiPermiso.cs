using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Menu.Core.Dominio.Entidades;

/// <summary>
/// Relación entre ComponenteUI y Permiso con flag de permitido/denegado
/// </summary>
public class ComponenteUiPermiso : EntidadAuditable
{
    public Guid IdComponenteUiPermiso { get; private set; }
    public Guid IdComponenteUI { get; private set; }
    public Guid IdPermiso { get; private set; }
    public bool Permitido { get; private set; }

    // Navegación
    public ComponenteUI ComponenteUI { get; private set; } = null!;
    public Permiso Permiso { get; private set; } = null!;

    // Constructor para EF Core
    private ComponenteUiPermiso() { }

    public ComponenteUiPermiso(
        Guid idComponenteUI,
        Guid idPermiso,
        bool permitido,
        string usuarioAuditoria)
    {
        IdComponenteUiPermiso = Guid.NewGuid();
        IdComponenteUI = idComponenteUI;
        IdPermiso = idPermiso;
        Permitido = permitido;

        MarcarCreacion(usuarioAuditoria);
    }

    public void CambiarPermiso(bool permitido, string usuarioAuditoria)
    {
        Permitido = permitido;
        MarcarModificacion(usuarioAuditoria);
    }

    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

