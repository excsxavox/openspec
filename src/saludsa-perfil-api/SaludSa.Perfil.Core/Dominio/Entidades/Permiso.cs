using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Perfil.Core.Dominio.Entidades;

/// <summary>
/// Representa un permiso en el sistema (Recurso + Acción)
/// </summary>
public class Permiso : EntidadAuditable
{
    public Guid IdPermiso { get; private set; }
    public string CodigoRecurso { get; private set; } = string.Empty;
    public string NombreRecurso { get; private set; } = string.Empty;
    public string CodigoAccion { get; private set; } = string.Empty;
    public string NombreAccion { get; private set; } = string.Empty;
    public string? DescripcionPermiso { get; private set; }

    // Navegación
    public ICollection<PerfilPermiso> PerfilPermisos { get; private set; } = new List<PerfilPermiso>();

    // Constructor para EF Core
    private Permiso() { }

    public Permiso(
        string codigoRecurso,
        string nombreRecurso,
        string codigoAccion,
        string nombreAccion,
        string? descripcionPermiso,
        string usuarioAuditoria)
    {
        IdPermiso = Guid.NewGuid();
        CodigoRecurso = codigoRecurso;
        NombreRecurso = nombreRecurso;
        CodigoAccion = codigoAccion;
        NombreAccion = nombreAccion;
        DescripcionPermiso = descripcionPermiso;

        MarcarCreacion(usuarioAuditoria);
    }

    public void Actualizar(
        string nombreRecurso,
        string nombreAccion,
        string? descripcionPermiso,
        string usuarioAuditoria)
    {
        NombreRecurso = nombreRecurso;
        NombreAccion = nombreAccion;
        DescripcionPermiso = descripcionPermiso;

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

