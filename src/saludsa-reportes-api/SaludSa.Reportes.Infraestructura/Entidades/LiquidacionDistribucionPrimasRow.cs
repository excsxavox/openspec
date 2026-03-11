using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de resultado del query de Liquidación Distribución de Primas (sl_rp_liquidacion_distribucion_primas con GROUP BY).
/// Usada para mapear el resultado de consultas LINQ con GroupBy.
/// </summary>
public class LiquidacionDistribucionPrimasRow
{
    [Column("FECHA_ANIO_MES")]
    public string? FechaAnioMes { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    /// <summary>SUM(MONTO_ASIGNADO); en Fabric puede ser decimal o bigint.</summary>
    [Column("MONTO_TOTAL")]
    public decimal? MontoTotal { get; set; }

    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }
}
