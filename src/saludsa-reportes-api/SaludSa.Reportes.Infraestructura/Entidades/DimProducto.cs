using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_dim_productos
/// </summary>
[Table("sl_rp_dim_productos")]
public class DimProducto
{
    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("CMP_PRODUCTO")]
    public string? CmpProducto { get; set; }

    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    [Column("NOMBRE_EMPRESA")]
    public string? NombreEmpresa { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("CMP_PLAN_PRODUCTO")]
    public string? CmpPlanProducto { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("CMP_NOMBRE_GRUPO_PRODUCTO")]
    public string? CmpNombreGrupoProducto { get; set; }

    [Column("CMP_DESCRIPCION_GRUPO_PRODUCTO")]
    public string? CmpDescripcionGrupoProducto { get; set; }

    [Column("CMP_FECHA_INICIO_VENTAS")]
    public DateTime? CmpFechaInicioVentas { get; set; }
}

