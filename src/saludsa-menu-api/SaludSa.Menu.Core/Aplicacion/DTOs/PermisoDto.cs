namespace SaludSa.Menu.Core.Aplicacion.DTOs;

/// <summary>
/// DTO para representar un permiso
/// </summary>
public class PermisoDto
{
    /// <summary>
    /// Identificador unico del permiso.
    /// </summary>
    public Guid IdPermiso { get; set; }

    /// <summary>
    /// Codigo del recurso asociado al permiso.
    /// </summary>
    public string CodigoRecurso { get; set; } = string.Empty;

    /// <summary>
    /// Nombre descriptivo del recurso.
    /// </summary>
    public string NombreRecurso { get; set; } = string.Empty;

    /// <summary>
    /// Codigo de la accion autorizada.
    /// </summary>
    public string CodigoAccion { get; set; } = string.Empty;

    /// <summary>
    /// Nombre descriptivo de la accion autorizada.
    /// </summary>
    public string NombreAccion { get; set; } = string.Empty;

    /// <summary>
    /// Ruta de API asociada al permiso.
    /// </summary>
    public string? API { get; set; }

    /// <summary>
    /// Descripcion funcional del permiso.
    /// </summary>
    public string? DescripcionPermiso { get; set; }

    /// <summary>
    /// Indica si el permiso esta activo.
    /// </summary>
    public bool Activo { get; set; }

    /// <summary>
    /// Indica si el permiso solo requiere autenticacion.
    /// </summary>
    public bool SoloRequiereAutenticacion { get; set; }
}

/// <summary>
/// DTO para crear un permiso
/// </summary>
public class CrearPermisoDto
{
    /// <summary>
    /// Codigo del recurso del permiso.
    /// </summary>
    public string CodigoRecurso { get; set; } = string.Empty;

    /// <summary>
    /// Nombre descriptivo del recurso.
    /// </summary>
    public string NombreRecurso { get; set; } = string.Empty;

    /// <summary>
    /// Codigo de la accion del permiso.
    /// </summary>
    public string CodigoAccion { get; set; } = string.Empty;

    /// <summary>
    /// Nombre descriptivo de la accion.
    /// </summary>
    public string NombreAccion { get; set; } = string.Empty;

    /// <summary>
    /// Ruta de API asociada al permiso.
    /// </summary>
    public string? API { get; set; }

    /// <summary>
    /// Descripcion funcional del permiso.
    /// </summary>
    public string? DescripcionPermiso { get; set; }

    /// <summary>
    /// Indica si solo se requiere autenticacion para permitir el acceso.
    /// </summary>
    public bool SoloRequiereAutenticacion { get; set; } = false;
}

/// <summary>
/// DTO para actualizar un permiso
/// </summary>
public class ActualizarPermisoDto
{
    /// <summary>
    /// Nuevo nombre del recurso.
    /// </summary>
    public string NombreRecurso { get; set; } = string.Empty;

    /// <summary>
    /// Nuevo nombre de la accion.
    /// </summary>
    public string NombreAccion { get; set; } = string.Empty;

    /// <summary>
    /// Nueva ruta de API asociada.
    /// </summary>
    public string? API { get; set; }

    /// <summary>
    /// Nueva descripcion del permiso.
    /// </summary>
    public string? DescripcionPermiso { get; set; }

    /// <summary>
    /// Nuevo indicador de solo autenticacion.
    /// </summary>
    public bool? SoloRequiereAutenticacion { get; set; }
}

/// <summary>
/// DTO para representar la relación ComponenteUI-Permiso
/// </summary>
public class ComponenteUiPermisoDto
{
    /// <summary>
    /// Identificador unico de la relacion.
    /// </summary>
    public Guid IdComponenteUiPermiso { get; set; }

    /// <summary>
    /// Identificador del componente UI.
    /// </summary>
    public Guid IdComponenteUI { get; set; }

    /// <summary>
    /// Identificador del permiso asociado.
    /// </summary>
    public Guid IdPermiso { get; set; }

    /// <summary>
    /// Indica si el permiso esta permitido para el componente.
    /// </summary>
    public bool Permitido { get; set; }

    /// <summary>
    /// Indica si la relacion esta activa.
    /// </summary>
    public bool Activo { get; set; }

    /// <summary>
    /// Informacion detallada del permiso relacionado.
    /// </summary>
    public PermisoDto? Permiso { get; set; }
}

/// <summary>
/// DTO para asignar un permiso a un componente UI
/// </summary>
public class AsignarPermisoAComponenteDto
{
    /// <summary>
    /// Identificador del permiso a asignar.
    /// </summary>
    public Guid IdPermiso { get; set; }

    /// <summary>
    /// Indica si el permiso se asigna como permitido.
    /// </summary>
    public bool Permitido { get; set; }
}

