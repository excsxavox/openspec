using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Menu.Core.Dominio.Entidades;

/// <summary>
/// Representa un componente de interfaz de usuario en el sistema
/// </summary>
public class ComponenteUI : EntidadAuditable
{
    public Guid IdComponenteUI { get; private set; }
    public Guid? IdComponentePadre { get; private set; }
    public string CodigoComponente { get; private set; } = string.Empty;
    public string NombreComponente { get; private set; } = string.Empty;
    public string? Ruta { get; private set; }
    public string? Icono { get; private set; }
    public int Orden { get; private set; }
    public bool EsVisible { get; private set; }

    // Navegación
    public ComponenteUI? ComponentePadre { get; private set; }
    public ICollection<ComponenteUI> ComponentesHijos { get; private set; } = new List<ComponenteUI>();
    public ICollection<ComponenteUiPermiso> ComponenteUiPermisos { get; private set; } = new List<ComponenteUiPermiso>();

    // Constructor para EF Core
    private ComponenteUI() { }

    public ComponenteUI(
        string codigoComponente,
        string nombreComponente,
        string? ruta,
        string? icono,
        int orden,
        bool esVisible,
        Guid? idComponentePadre,
        string usuarioAuditoria)
    {
        IdComponenteUI = Guid.NewGuid();
        CodigoComponente = codigoComponente;
        NombreComponente = nombreComponente;
        Ruta = ruta;
        Icono = icono;
        Orden = orden;
        EsVisible = esVisible;
        IdComponentePadre = idComponentePadre;

        MarcarCreacion(usuarioAuditoria);
    }

    public void Actualizar(
        string nombreComponente,
        string? ruta,
        string? icono,
        int orden,
        bool esVisible,
        Guid? idComponentePadre,
        string usuarioAuditoria)
    {
        NombreComponente = nombreComponente;
        Ruta = ruta;
        Icono = icono;
        Orden = orden;
        EsVisible = esVisible;
        IdComponentePadre = idComponentePadre;

        MarcarModificacion(usuarioAuditoria);
    }

    public void CambiarVisibilidad(bool esVisible, string usuarioAuditoria)
    {
        EsVisible = esVisible;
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

