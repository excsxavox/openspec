using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_metricas_servicio
/// </summary>
[Table("sl_rp_metricas_servicio")]
public class MetricaServicio
{
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("TOTAL_CITAS")]
    public long? TotalCitas { get; set; }

    [Column("TOTAL_QUEJAS")]
    public long? TotalQuejas { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}

