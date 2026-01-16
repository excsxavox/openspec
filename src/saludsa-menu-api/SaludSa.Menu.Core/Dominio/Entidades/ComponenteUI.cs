using SaludSa.Compartido.Dominio.Entidades;
using System.Diagnostics.CodeAnalysis;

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
    [SuppressMessage(
        "Major Code Smell",
        "S1144:Unused private types or members should be removed",
        Justification = "Propiedad de navegación requerida por EF Core para materializar la jerarquía.")]
    public ComponenteUI? ComponentePadre { get; private set; }
    public ICollection<ComponenteUI> ComponentesHijos { get; private set; } = new List<ComponenteUI>();
    public ICollection<ComponenteUiPermiso> ComponenteUiPermisos { get; private set; } = new List<ComponenteUiPermiso>();

    // Constructor para EF Core
    private ComponenteUI() { }

    public ComponenteUI(DatosComponenteUI datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        IdComponenteUI = Guid.NewGuid();
        CodigoComponente = datos.CodigoComponente;
        NombreComponente = datos.NombreComponente;
        Ruta = datos.Ruta;
        Icono = datos.Icono;
        Orden = datos.Orden;
        EsVisible = datos.EsVisible;
        IdComponentePadre = datos.IdComponentePadre;

        MarcarCreacion(datos.UsuarioAuditoria);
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

public sealed record DatosComponenteUI(
    string CodigoComponente,
    string NombreComponente,
    string? Ruta,
    string? Icono,
    int Orden,
    bool EsVisible,
    Guid? IdComponentePadre,
    string UsuarioAuditoria);

public static class FabricaComponenteUI
{
    public static ComponenteUI Crear(DatosComponenteUI datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        return new ComponenteUI(datos);
    }
}

