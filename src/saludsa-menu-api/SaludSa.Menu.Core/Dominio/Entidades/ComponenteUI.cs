using SaludSa.Compartido.Dominio.Entidades;
using System.Diagnostics.CodeAnalysis;

namespace SaludSa.Menu.Core.Dominio.Entidades;

/// <summary>
/// Representa un componente de interfaz de usuario en el sistema
/// </summary>
public class ComponenteUI : EntidadAuditable
{
    /// <summary>
    /// Identificador unico del componente.
    /// </summary>
    public Guid IdComponenteUI { get; private set; }

    /// <summary>
    /// Identificador del componente padre, cuando aplica.
    /// </summary>
    public Guid? IdComponentePadre { get; private set; }

    /// <summary>
    /// Codigo funcional del componente.
    /// </summary>
    public string CodigoComponente { get; private set; } = string.Empty;

    /// <summary>
    /// Nombre visible del componente.
    /// </summary>
    public string NombreComponente { get; private set; } = string.Empty;

    /// <summary>
    /// Ruta de navegacion asociada al componente.
    /// </summary>
    public string? Ruta { get; private set; }

    /// <summary>
    /// Icono asociado al componente.
    /// </summary>
    public string? Icono { get; private set; }

    /// <summary>
    /// Orden de presentacion del componente.
    /// </summary>
    public int Orden { get; private set; }

    /// <summary>
    /// Indica si el componente debe mostrarse.
    /// </summary>
    public bool EsVisible { get; private set; }

    // Navegación
    [SuppressMessage(
        "Major Code Smell",
        "S1144:Unused private types or members should be removed",
        Justification = "Propiedad de navegación requerida por EF Core para materializar la jerarquía.")]
    /// <summary>
    /// Referencia de navegacion al componente padre.
    /// </summary>
    public ComponenteUI? ComponentePadre { get; private set; }

    /// <summary>
    /// Coleccion de componentes hijos.
    /// </summary>
    public ICollection<ComponenteUI> ComponentesHijos { get; private set; } = new List<ComponenteUI>();

    /// <summary>
    /// Coleccion de relaciones entre componente y permisos.
    /// </summary>
    public ICollection<ComponenteUiPermiso> ComponenteUiPermisos { get; private set; } = new List<ComponenteUiPermiso>();

    // Constructor para EF Core
    private ComponenteUI() { }

    /// <summary>
    /// Constructor de la entidad ComponenteUI
    /// </summary>
    /// <param name="datos">Datos del componente UI</param>
    /// <exception cref="ArgumentNullException">Si los datos son null</exception>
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

    /// <summary>
    /// Actualiza los datos configurables del componente.
    /// </summary>
    /// <param name="nombreComponente">Nuevo nombre del componente</param>
    /// <param name="ruta">Nueva ruta de navegacion</param>
    /// <param name="icono">Nuevo icono</param>
    /// <param name="orden">Nuevo orden de presentacion</param>
    /// <param name="esVisible">Nuevo estado de visibilidad</param>
    /// <param name="idComponentePadre">Nuevo identificador del componente padre</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualizacion</param>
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

    /// <summary>
    /// Cambia la visibilidad del componente
    /// </summary>
    /// <param name="esVisible">Nuevo valor de visibilidad</param>
    /// <param name="usuarioAuditoria">Usuario que realiza el cambio</param>
    public void CambiarVisibilidad(bool esVisible, string usuarioAuditoria)
    {
        EsVisible = esVisible;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Marca el componente como eliminado (soft delete)
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la eliminación</param>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Reactiva un componente previamente eliminado
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la reactivación</param>
    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

/// <summary>
/// Datos requeridos para crear un componente UI.
/// </summary>
/// <param name="CodigoComponente">Codigo funcional del componente</param>
/// <param name="NombreComponente">Nombre visible del componente</param>
/// <param name="Ruta">Ruta de navegacion</param>
/// <param name="Icono">Icono del componente</param>
/// <param name="Orden">Orden de presentacion</param>
/// <param name="EsVisible">Estado de visibilidad</param>
/// <param name="IdComponentePadre">Identificador del componente padre</param>
/// <param name="UsuarioAuditoria">Usuario que registra la creacion</param>
public sealed record DatosComponenteUI(
    string CodigoComponente,
    string NombreComponente,
    string? Ruta,
    string? Icono,
    int Orden,
    bool EsVisible,
    Guid? IdComponentePadre,
    string UsuarioAuditoria);

/// <summary>
/// Factory para crear instancias de ComponenteUI
/// </summary>
public static class FabricaComponenteUI
{
    /// <summary>
    /// Crea una nueva instancia de ComponenteUI
    /// </summary>
    /// <param name="datos">Datos del componente UI</param>
    /// <returns>Nueva instancia de ComponenteUI</returns>
    /// <exception cref="ArgumentNullException">Si los datos son null</exception>
    public static ComponenteUI Crear(DatosComponenteUI datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        return new ComponenteUI(datos);
    }
}

