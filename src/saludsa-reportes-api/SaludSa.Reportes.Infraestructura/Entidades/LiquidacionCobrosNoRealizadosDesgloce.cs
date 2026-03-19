using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad para la tabla sl_rp_liquidacion_cobros_no_realizados_desgloce.
/// Consulta con filtros por CMP_FECHA_A_PAGAR (periodo = mes con fin min(último día mes, hoy)), CMP_FECHA_PAGADA (no cobrado en periodo) y lista agregada por mes de vigencia (ID, FECHA).
/// </summary>
public class LiquidacionCobrosNoRealizadosDesgloce : LiquidacionDesgloseFacturacionComun
{
    [Column("CMP_FECHA_A_PAGAR")]
    public DateTime? CmpFechaAPagar { get; set; }

    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }
}
