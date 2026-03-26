namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// DTO para los resultados de la consulta recursiva de jerarquía completa
/// </summary>
public class JerarquiaCompletaDto
{
    // Campos de CompaniaNegocio
    public Guid IdTenant { get; set; }
    public Guid IdCompania { get; set; }
    public Guid? IdCompaniaRelacionada { get; set; }
    public Guid IdCodigoRol { get; set; }
    public string CodigoRol { get; set; } = string.Empty;
    public string NombreRol { get; set; } = string.Empty;
    public int? IdAffinity { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    
    // Campos de Compania
    public Guid CompaniaIdCompania { get; set; }
    public string? CodigoCompania { get; set; }
    public string RazonSocial { get; set; } = string.Empty;
    public int TipoCompania { get; set; }
    public bool CompaniaActivo { get; set; }
    
    // Campo adicional para ordenamiento jerárquico
    public int Nivel { get; set; }
}
