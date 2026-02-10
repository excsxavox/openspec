namespace SaludSa.Compartido.Aplicacion.DTOs;

/// <summary>
/// DTO con información de un permiso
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
