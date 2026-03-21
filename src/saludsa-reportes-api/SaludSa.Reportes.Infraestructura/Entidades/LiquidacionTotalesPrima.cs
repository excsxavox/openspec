using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad para la tabla <c>sl_rp_liquidacion_totales_prima</c>.
/// Consulta vía LINQ/EF con filtros, <c>GroupBy</c> y sumas para el reporte pop-up tarifas / totales prima.
/// </summary>
public class LiquidacionTotalesPrima
{
    /// <summary>
    /// Nombre comercial de la empresa (sponsor).
    /// </summary>
    [Column("CMP_NOMBRE_EMPRESA")]
    public string? CmpNombreEmpresa { get; set; }

    /// <summary>
    /// Nombre del producto.
    /// </summary>
    [Column("CMP_PRODUCTO")]
    public string? CmpProducto { get; set; }

    /// <summary>
    /// Nombre del grupo de producto.
    /// </summary>
    [Column("CMP_NOMBRE_GRUPO_PRODUCTO")]
    public string? CmpNombreGrupoProducto { get; set; }

    /// <summary>
    /// Descripción del plan.
    /// </summary>
    [Column("PLAN")]
    public string? Plan { get; set; }

    /// <summary>
    /// Valor de prima por fila.
    /// </summary>
    [Column("PRIMA")]
    public decimal? Prima { get; set; }

    /// <summary>
    /// Identificador de empresa (sponsor).
    /// </summary>
    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    /// <summary>
    /// Identificador de producto.
    /// </summary>
    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    /// <summary>
    /// Identificador de plan producto.
    /// </summary>
    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    /// <summary>
    /// Identificador de grupo de producto.
    /// </summary>
    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    /// <summary>
    /// Fecha en que se considera pagada la cuota (filtro del reporte).
    /// </summary>
    [Column("CMP_FECHA_PAGADA")]
    public DateTime? CmpFechaPagada { get; set; }

    /// <summary>
    /// Monto asociado al registro (para sumar cuando el estado de pago es pagado).
    /// </summary>
    [Column("CMP_MONTO")]
    public decimal? CmpMonto { get; set; }

    /// <summary>
    /// Identificador del estado de pago (p. ej. 6 = pagado para <c>TOTAL_PAGADO</c>).
    /// </summary>
    [Column("ID_ESTADO_DE_PAGO")]
    public short? IdEstadoDePago { get; set; }

    /// <summary>
    /// Total tarifa del grupo de columnas de dimensión.
    /// </summary>
    [Column("TOTAL_TARIFA")]
    public decimal? TotalTarifa { get; set; }
}
