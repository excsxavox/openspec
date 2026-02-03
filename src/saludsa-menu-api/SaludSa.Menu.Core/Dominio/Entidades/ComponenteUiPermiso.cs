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

    /// <summary>
    /// Constructor de la relación ComponenteUI-Permiso
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="idPermiso">ID del permiso</param>
    /// <param name="permitido">Indica si el permiso está permitido o denegado</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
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

    /// <summary>
    /// Cambia el estado del permiso (permitido/denegado)
    /// </summary>
    /// <param name="permitido">Nuevo estado del permiso</param>
    /// <param name="usuarioAuditoria">Usuario que realiza el cambio</param>
    public void CambiarPermiso(bool permitido, string usuarioAuditoria)
    {
        Permitido = permitido;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Marca la relación como eliminada (soft delete)
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la eliminación</param>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Reactiva una relación previamente eliminada
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la reactivación</param>
    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

