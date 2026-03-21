using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Columnas comunes de las tablas/vistas de desglose de liquidación usadas en reportes de facturación
/// (pagos mensuales primer y segundo pago, cobros no realizados).
/// </summary>
public abstract class LiquidacionDesgloseFacturacionComun
{
    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("ID_PLAN_DETALLE")]
    public int? IdPlanDetalle { get; set; }

    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("ID_PAGO_CUOTA")]
    public int? IdPagoCuota { get; set; }

    [Column("MES")]
    public int? Mes { get; set; }

    [Column("ANIO")]
    public int? Anio { get; set; }

    [Column("MES_LETRAS")]
    public string? MesLetras { get; set; }

    [Column("CMP_FECHA_PAGADA")]
    public DateTime? CmpFechaPagada { get; set; }
}
