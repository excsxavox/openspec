using System.Diagnostics.CodeAnalysis;
using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Menu.Core.Dominio.Entidades;

/// <summary>
/// Representa un permiso en el sistema (Recurso + Acción)
/// </summary>
public class Permiso : EntidadAuditable
{
    /// <summary>
    /// Identificador unico del permiso.
    /// </summary>
    public Guid IdPermiso { get; private set; }

    /// <summary>
    /// Codigo del recurso asociado al permiso.
    /// </summary>
    public string CodigoRecurso { get; private set; } = string.Empty;

    /// <summary>
    /// Nombre descriptivo del recurso.
    /// </summary>
    public string NombreRecurso { get; private set; } = string.Empty;

    /// <summary>
    /// Codigo de la accion autorizada.
    /// </summary>
    public string CodigoAccion { get; private set; } = string.Empty;

    /// <summary>
    /// Ruta de API asociada al permiso.
    /// </summary>
    public string? API { get; private set; }

    /// <summary>
    /// Nombre descriptivo de la accion autorizada.
    /// </summary>
    public string NombreAccion { get; private set; } = string.Empty;

    /// <summary>
    /// Descripcion funcional del permiso.
    /// </summary>
    public string? DescripcionPermiso { get; private set; }

    /// <summary>
    /// Indica si el permiso solo requiere autenticacion.
    /// </summary>
    public bool SoloRequiereAutenticacion { get; private set; }

    // Navegación
    /// <summary>
    /// Relaciones entre componentes UI y este permiso.
    /// </summary>
    public ICollection<ComponenteUiPermiso> ComponenteUiPermisos { get; private set; } = new List<ComponenteUiPermiso>();

    // Constructor para EF Core
    private Permiso() { }

    /// <summary>
    /// Constructor de la entidad Permiso
    /// </summary>
    /// <param name="codigoRecurso">Código del recurso</param>
    /// <param name="nombreRecurso">Nombre del recurso</param>
    /// <param name="codigoAccion">Código de la acción</param>
    /// <param name="nombreAccion">Nombre de la acción</param>
    /// <param name="api">API asociada (opcional)</param>
    /// <param name="descripcionPermiso">Descripción del permiso (opcional)</param>
    /// <param name="soloRequiereAutenticacion">Indica si el permiso solo requiere autenticación (no necesita estar asignado al usuario)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    [SuppressMessage("csharpsquid", "S107", 
    Justification = "El constructor requiere 8 parámetros para inicializar correctamente la entidad Permiso con todos sus campos obligatorios y opcionales")]
    public Permiso(
        string codigoRecurso,
        string nombreRecurso,
        string codigoAccion,
        string nombreAccion,
        string? api,
        string? descripcionPermiso,
        bool soloRequiereAutenticacion,
        string usuarioAuditoria)
    {
        IdPermiso = Guid.NewGuid();
        CodigoRecurso = codigoRecurso;
        NombreRecurso = nombreRecurso;
        CodigoAccion = codigoAccion;
        NombreAccion = nombreAccion;
        API = api;
        DescripcionPermiso = descripcionPermiso;
        SoloRequiereAutenticacion = soloRequiereAutenticacion;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del permiso
    /// </summary>
    /// <param name="nombreRecurso">Nuevo nombre del recurso</param>
    /// <param name="nombreAccion">Nuevo nombre de la acción</param>
    /// <param name="api">Nueva API asociada (opcional)</param>
    /// <param name="descripcionPermiso">Nueva descripción del permiso (opcional)</param>
    /// <param name="soloRequiereAutenticacion">Indica si el permiso solo requiere autenticación</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    public void Actualizar(
        string nombreRecurso,
        string nombreAccion,
        string? api,
        string? descripcionPermiso,
        bool soloRequiereAutenticacion,
        string usuarioAuditoria)
    {
        NombreRecurso = nombreRecurso;
        NombreAccion = nombreAccion;
        API = api;
        DescripcionPermiso = descripcionPermiso;
        SoloRequiereAutenticacion = soloRequiereAutenticacion;

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Marca el permiso como eliminado (soft delete)
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la eliminación</param>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Reactiva un permiso previamente eliminado
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la reactivación</param>
    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

