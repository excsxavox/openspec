using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de resultado del query de Liquidación Mensual por Producto (sl_rp_liquidacion_mensual_producto).
/// Entidad keyless solo para FromSqlRaw.
/// </summary>
public class LiquidacionMensualProductoRow
{
    [Column("FECHA_ANIO_MES")]
    public string? FechaAnioMes { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    /// <summary>En Fabric puede ser decimal o bigint; mapeamos decimal? y convertimos desde long si aplica en el mapper.</summary>
    [Column("MONTO_TOTAL")]
    public decimal? MontoTotal { get; set; }

    /// <summary>En Fabric suele ser bigint (Int64).</summary>
    [Column("NUMERO_PAGOS")]
    public long? NumeroPagos { get; set; }

    [Column("TARIFA_VIGENTE")]
    public string? TarifaVigente { get; set; }

    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }
}
