using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad para la tabla sl_rp_liquidacion_cobros_no_realizados_desgloce.
/// Consulta con filtros por CMP_FECHA_A_PAGAR (periodo = mes con fin min(último día mes, hoy)), CMP_FECHA_PAGADA (no cobrado en periodo) y lista agregada por mes de vigencia (ID, FECHA).
/// </summary>
public class LiquidacionCobrosNoRealizadosDesgloce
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

    [Column("CMP_FECHA_A_PAGAR")]
    public DateTime? CmpFechaAPagar { get; set; }

    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }
}
