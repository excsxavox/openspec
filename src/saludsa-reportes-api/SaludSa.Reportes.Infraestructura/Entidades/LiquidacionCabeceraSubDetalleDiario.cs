using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad para la tabla sl_rp_liquidacion_cabecera_sub_detalle_diario (facturación / liquidación).
/// </summary>
public class LiquidacionCabeceraSubDetalleDiario
{
    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    [Column("NOMBRE_EMPRESA")]
    public string? NombreEmpresa { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("ID_PLAN_DETALLE")]
    public int? IdPlanDetalle { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    [Column("FECHA_ANIO")]
    public string? FechaAnio { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    [Column("TARIFA")]
    public string? Tarifa { get; set; }

    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }
}
