using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de la tabla sl_rp_liquidacion_cabecera_resumen.
/// Se usa como base del reporte de Liquidación Resumen (join con pagos mensuales y totales devoluciones).
/// </summary>
public class LiquidacionCabeceraResumen
{
    [Column("FECHA_ANIO_MES")]
    public string? FechaAnioMes { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    [Column("PLANES_VENDIDO")]
    public long? PlanesVendido { get; set; }

    [Column("COBROS_REALIZADOS")]
    public long? CobrosRealizados { get; set; }

    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }
}
