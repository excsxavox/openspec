using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Perfil.Core.Dominio.Entidades;

/// <summary>
/// Relación entre Perfil y ComponenteUI con acciones permitidas
/// </summary>
public class PerfilComponenteUI : EntidadAuditable
{
    public Guid IdPerfilComponente { get; private set; }
    public Guid IdPerfil { get; private set; }
    public Guid IdComponenteUI { get; private set; }
    public bool EsVisible { get; private set; }

    // Navegación
    public Perfil Perfil { get; private set; } = null!;

    // Constructor para EF Core
    private PerfilComponenteUI() { }

    /// <summary>
    /// Constructor de la relación Perfil-ComponenteUI
    /// </summary>
    /// <param name="idPerfil">ID del perfil</param>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="esVisible">Indica si el componente es visible para este perfil</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    public PerfilComponenteUI(
        Guid idPerfil,
        Guid idComponenteUI,
        bool esVisible,
        string usuarioAuditoria)
    {
        IdPerfilComponente = Guid.NewGuid();
        IdPerfil = idPerfil;
        IdComponenteUI = idComponenteUI;
        EsVisible = esVisible;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza la visibilidad del componente para este perfil
    /// </summary>
    /// <param name="esVisible">Nuevo valor de visibilidad</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    public void ActualizarVisibilidad(bool esVisible, string usuarioAuditoria)
    {
        EsVisible = esVisible;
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

