using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Perfil.Core.Dominio.Entidades;

/// <summary>
/// Representa un perfil de usuario en el sistema
/// </summary>
public class Perfil : EntidadAuditable
{
    public Guid IdPerfil { get; private set; }
    public string CodigoPerfil { get; private set; } = string.Empty;
    public string NombrePerfil { get; private set; } = string.Empty;

    // Navegación
    public ICollection<PerfilComponenteUI> PerfilComponentesUI { get; private set; } = new List<PerfilComponenteUI>();
    public ICollection<PerfilPermiso> PerfilPermisos { get; private set; } = new List<PerfilPermiso>();

    // Constructor para EF Core
    private Perfil() { }

    public Perfil(
        string codigoPerfil,
        string nombrePerfil,
        string usuarioAuditoria)
    {
        IdPerfil = Guid.NewGuid();
        CodigoPerfil = codigoPerfil;
        NombrePerfil = nombrePerfil;

        MarcarCreacion(usuarioAuditoria);
    }

    public void Actualizar(
        string nombrePerfil,
        string usuarioAuditoria)
    {
        NombrePerfil = nombrePerfil;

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

