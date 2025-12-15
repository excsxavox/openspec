using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_metricas_devolucion
/// </summary>
[Table("sl_rp_metricas_devolucion")]
public class MetricaDevolucion
{
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("VALORES_DEVUELTOS")]
    public decimal? ValoresDevueltos { get; set; }

    [Column("ULTIMA_FECHA_DEVOLUCION")]
    public DateTime? UltimaFechaDevolucion { get; set; }

    [Column("TOTAL_DEVOLUCIONES")]
    public long? TotalDevoluciones { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}

