using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_dim_productos
/// </summary>
[Table("sl_rp_dim_productos")]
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
    [Column("CMP_PRODUCTO")]
    public string? Producto { get; set; }

    /// <summary>
    /// Identificador único de la empresa
    /// </summary>
    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    /// <summary>
    /// Nombre de la empresa
    /// </summary>
    [Column("NOMBRE_EMPRESA")]
    public string? NombreEmpresa { get; set; }

    /// <summary>
    /// Identificador único del plan de producto
    /// </summary>
    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    /// <summary>
    /// Nombre del plan de producto
    /// </summary>
    [Column("CMP_PLAN_PRODUCTO")]
    public string? PlanProducto { get; set; }

    /// <summary>
    /// Fecha en que se cargó el registro en el sistema
    /// </summary>
    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    /// <summary>
    /// Identificador único del grupo de producto
    /// </summary>
    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    /// <summary>
    /// Nombre del grupo de producto
    /// </summary>
    [Column("CMP_NOMBRE_GRUPO_PRODUCTO")]
    public string? CmpNombreGrupoProducto { get; set; }

    /// <summary>
    /// Descripción del grupo de producto
    /// </summary>
    [Column("CMP_DESCRIPCION_GRUPO_PRODUCTO")]
    public string? CmpDescripcionGrupoProducto { get; set; }

    /// <summary>
    /// Fecha de inicio de ventas del plan
    /// </summary>
    [Column("CMP_FECHA_INICIO_VENTAS")]
    public DateTime? FechaActivacionPlan { get; set; }
}

