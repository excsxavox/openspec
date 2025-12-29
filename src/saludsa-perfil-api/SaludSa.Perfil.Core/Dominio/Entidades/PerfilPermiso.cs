using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Perfil.Core.Dominio.Entidades;

/// <summary>
/// Relación entre Perfil y Permiso con flag de permitido/denegado
/// </summary>
public class PerfilPermiso : EntidadAuditable
{
    public int IdPerfilPermiso { get; private set; }
    public Guid IdPerfil { get; private set; }
    public Guid IdPermiso { get; private set; }
    public bool Permitido { get; private set; }

    // Navegación
    public Perfil Perfil { get; private set; } = null!;
    // Permiso ahora está en otro microservicio (Menu), solo mantenemos el GUID

    // Constructor para EF Core
    private PerfilPermiso() { }

    public PerfilPermiso(
        Guid idPerfil,
        Guid idPermiso,
        bool permitido,
        string usuarioAuditoria)
    {
        IdPerfil = idPerfil;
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

