using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad para la tabla sl_rp_liquidacion_totales_cabecera.
/// Consulta vía LINQ/EF con filtros y GroupBy para el reporte de liquidación totales cabecera.
/// </summary>
public class LiquidacionTotalesCabecera
{
    [Column("CMP_NOMBRE_EMPRESA")]
    public string? CmpNombreEmpresa { get; set; }

    [Column("CMP_PRODUCTO")]
    public string? CmpProducto { get; set; }

    [Column("CMP_NOMBRE_GRUPO_PRODUCTO")]
    public string? CmpNombreGrupoProducto { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("MES_PAGO")]
    public DateTime? MesPago { get; set; }

    [Column("PAGOS")]
    public decimal? Pagos { get; set; }

    [Column("DEVOLUCIONES")]
    public decimal? Devoluciones { get; set; }

    [Column("NUMERO_PAGOS")]
    public long? NumeroPagos { get; set; }

    [Column("NUMERO_DEVOLUCIONES")]
    public long? NumeroDevoluciones { get; set; }

    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("CMP_FECHA_PAGADA")]
    public DateTime? CmpFechaPagada { get; set; }
}
