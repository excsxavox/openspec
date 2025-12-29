using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Menu.Core.Dominio.Entidades;

/// <summary>
/// Representa un permiso en el sistema (Recurso + Acción)
/// </summary>
public class Permiso : EntidadAuditable
{
    public Guid IdPermiso { get; private set; }
    public string CodigoRecurso { get; private set; } = string.Empty;
    public string NombreRecurso { get; private set; } = string.Empty;
    public string CodigoAccion { get; private set; } = string.Empty;
    public string? API { get; private set; }
    public string NombreAccion { get; private set; } = string.Empty;
    public string? DescripcionPermiso { get; private set; }

    // Navegación
    public ICollection<ComponenteUiPermiso> ComponenteUiPermisos { get; private set; } = new List<ComponenteUiPermiso>();

    // Constructor para EF Core
    private Permiso() { }

    public Permiso(
        string codigoRecurso,
        string nombreRecurso,
        string codigoAccion,
        string nombreAccion,
        string? api,
        string? descripcionPermiso,
        string usuarioAuditoria)
    {
        IdPermiso = Guid.NewGuid();
        CodigoRecurso = codigoRecurso;
        NombreRecurso = nombreRecurso;
        CodigoAccion = codigoAccion;
        NombreAccion = nombreAccion;
        API = api;
        DescripcionPermiso = descripcionPermiso;

        MarcarCreacion(usuarioAuditoria);
    }

    public void Actualizar(
        string nombreRecurso,
        string nombreAccion,
        string? api,
        string? descripcionPermiso,
        string usuarioAuditoria)
    {
        NombreRecurso = nombreRecurso;
        NombreAccion = nombreAccion;
        API = api;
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

