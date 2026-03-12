using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad para la tabla sl_rp_liquidacion_distribucion_primas.
/// Usada para consultas con Entity Framework Core (LINQ).
/// </summary>
public class LiquidacionDistribucionPrima
{
    [Column("FECHA_ANIO_MES")]
    public string? FechaAnioMes { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    /// <summary>MONTO_ASIGNADO; en Fabric puede ser decimal o bigint.</summary>
    [Column("MONTO_ASIGNADO")]
    public decimal? MontoAsignado { get; set; }

    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }
}
