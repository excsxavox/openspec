using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_dim_producto
/// </summary>
[Table("sl_rp_dim_producto")]
public class DimProducto
{
    /// <summary>
    /// Identificador único del producto
    /// </summary>
    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    /// <summary>
    /// Nombre del producto
    /// </summary>
    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    /// <summary>
    /// Identificador único del grupo de producto
    /// </summary>
    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    /// <summary>
    /// Fecha en que se cargó el registro en el sistema
    /// </summary>
    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    /// <summary>
    /// IdEmpresa (mapea a ID_SPONSOR para compatibilidad con AlertasRepositorio)
    /// </summary>
    [Column("ID_SPONSOR")]
    public short? IdEmpresa { get; set; }

    /// <summary>
    /// NombreEmpresa (mapea a SPONSOR para compatibilidad con AlertasRepositorio)
    /// </summary>
    [Column("SPONSOR")]
    public string? NombreEmpresa { get; set; }

    /// <summary>
    /// Alias de IdEmpresa para código que use IdSponsor
    /// </summary>
    [NotMapped]
    public short? IdSponsor { get => IdEmpresa; set => IdEmpresa = value; }

    /// <summary>
    /// Alias de NombreEmpresa para código que use Sponsor
    /// </summary>
    [NotMapped]
    public string? Sponsor { get => NombreEmpresa; set => NombreEmpresa = value; }

    /// <summary>
    /// Nombre del grupo de producto (sl_rp_dim_producto no lo tiene; se usa null para compatibilidad)
    /// </summary>
    [NotMapped]
    public string? CmpNombreGrupoProducto { get; set; }

    /// <summary>
    /// Identificador único del plan de producto (no existe en sl_rp_dim_producto actual)
    /// </summary>
    [NotMapped]
    public int? IdPlanProducto { get; set; }

    /// <summary>
    /// Nombre del plan de producto (no existe en sl_rp_dim_producto actual)
    /// </summary>
    [NotMapped]
    public string? PlanProducto { get; set; }
}

