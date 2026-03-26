using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Menu.Core.Dominio.Entidades;

/// <summary>
/// Relación entre ComponenteUI y Permiso con flag de permitido/denegado
/// </summary>
public class ComponenteUiPermiso : EntidadAuditable
{
    /// <summary>
    /// Identificador unico de la relacion.
    /// </summary>
    public Guid IdComponenteUiPermiso { get; private set; }

    /// <summary>
    /// Identificador del componente UI.
    /// </summary>
    public Guid IdComponenteUI { get; private set; }

    /// <summary>
    /// Identificador del permiso asociado.
    /// </summary>
    public Guid IdPermiso { get; private set; }

    /// <summary>
    /// Indica si el permiso se encuentra permitido.
    /// </summary>
    public bool Permitido { get; private set; }

    // Navegación
    /// <summary>
    /// Referencia de navegacion al componente UI.
    /// </summary>
    public ComponenteUI ComponenteUI { get; private set; } = null!;

    /// <summary>
    /// Referencia de navegacion al permiso.
    /// </summary>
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

