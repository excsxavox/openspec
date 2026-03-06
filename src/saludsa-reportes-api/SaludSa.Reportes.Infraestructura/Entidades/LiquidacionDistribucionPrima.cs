using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de la tabla sl_rp_liquidacion_distribucion_primas (detalle antes de agrupar).
/// Se consulta vía Entity Framework con GroupBy para obtener el reporte.
/// </summary>
public class LiquidacionDistribucionPrima
{
    /// <summary>
    /// Período año-mes (formato YYYYMM).
    /// </summary>
    [Column("FECHA_ANIO_MES")]
    public string? FechaAnioMes { get; set; }

    /// <summary>
    /// Identificador del plan producto.
    /// </summary>
    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    /// <summary>
    /// Nombre del sponsor.
    /// </summary>
    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    /// <summary>
    /// Monto asignado en la fila (se agrupa con SUM en el reporte).
    /// </summary>
    [Column("MONTO_ASIGNADO")]
    public decimal? MontoAsignado { get; set; }

    /// <summary>
    /// Códigos de filtrado en formato JSON.
    /// </summary>
    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    /// <summary>
    /// Descripciones para visualización en formato JSON.
    /// </summary>
    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }
}
