using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de la tabla sl_rp_liquidacion_totales_devoluciones.
/// Se hace LEFT JOIN por FechaAnioMes, IdSponsor, IdPlanProducto en el reporte de Liquidación Resumen.
/// </summary>
public class LiquidacionTotalDevolucion
{
    [Column("FECHA_ANIO_MES")]
    public string? FechaAnioMes { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("TOTAL_SD")]
    public decimal? TotalSd { get; set; }

    [Column("DEVOLUCIONES")]
    public decimal? Devoluciones { get; set; }

    [Column("TOTAL_VENTAS")]
    public decimal? TotalVentas { get; set; }

    [Column("CMP_VALOR_NOTAS")]
    public decimal? CmpValorNotas { get; set; }
}
