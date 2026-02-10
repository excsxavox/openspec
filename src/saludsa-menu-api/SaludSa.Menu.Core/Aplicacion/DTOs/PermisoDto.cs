namespace SaludSa.Menu.Core.Aplicacion.DTOs;

/// <summary>
/// DTO para representar un permiso
/// </summary>
public class PermisoDto
{
    public Guid IdPermiso { get; set; }
    public string CodigoRecurso { get; set; } = string.Empty;
    public string NombreRecurso { get; set; } = string.Empty;
    public string CodigoAccion { get; set; } = string.Empty;
    public string NombreAccion { get; set; } = string.Empty;
    public string? API { get; set; }
    public string? DescripcionPermiso { get; set; }
    public bool Activo { get; set; }
    public bool SoloRequiereAutenticacion { get; set; }
}

/// <summary>
/// DTO para crear un permiso
/// </summary>
public class CrearPermisoDto
{
    public string CodigoRecurso { get; set; } = string.Empty;
    public string NombreRecurso { get; set; } = string.Empty;
    public string CodigoAccion { get; set; } = string.Empty;
    public string NombreAccion { get; set; } = string.Empty;
    public string? API { get; set; }
    public string? DescripcionPermiso { get; set; }
    public bool SoloRequiereAutenticacion { get; set; } = false;
}

/// <summary>
/// DTO para actualizar un permiso
/// </summary>
public class ActualizarPermisoDto
{
    public string NombreRecurso { get; set; } = string.Empty;
    public string NombreAccion { get; set; } = string.Empty;
    public string? API { get; set; }
    public string? DescripcionPermiso { get; set; }
    public bool? SoloRequiereAutenticacion { get; set; }
}

/// <summary>
/// DTO para representar la relación ComponenteUI-Permiso
/// </summary>
public class ComponenteUiPermisoDto
{
    public Guid IdComponenteUiPermiso { get; set; }
    public Guid IdComponenteUI { get; set; }
    public Guid IdPermiso { get; set; }
    public bool Permitido { get; set; }
    public bool Activo { get; set; }
    public PermisoDto? Permiso { get; set; }
}

/// <summary>
/// DTO para asignar un permiso a un componente UI
/// </summary>
public class AsignarPermisoAComponenteDto
{
    public Guid IdPermiso { get; set; }
    public bool Permitido { get; set; }
}

