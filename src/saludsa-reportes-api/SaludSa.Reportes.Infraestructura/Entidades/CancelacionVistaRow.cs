using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de resultado del query de cancelaciones desde sl_rp_cancelaciones_automaticas y sl_rp_cancelaciones_retenidas.
/// Entidad keyless para proyección LINQ y FromSqlRaw.
/// Las columnas AMOSTRAR, EJECUTIVO_CALL_CENTER, OBSERVACION_CANCELACION, PLAN, PRODUCTO, GRUPO_PRODUCTO, ID_PLAN
/// se alían en el SQL para coincidir con los nombres esperados por el DTO.
/// </summary>
public class CancelacionVistaRow : CancelacionVistaRowBase
{
    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("RESPONSABLE_CANCELACION")]
    public string? ResponsableCancelacion { get; set; }

    [Column("OBSERVACIONES")]
    public string? Observaciones { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("CMP_PLAN_PRODUCTO")]
    public string? CmpPlanProducto { get; set; }

    [Column("CMP_PRODUCTO")]
    public string? CmpProducto { get; set; }

    [Column("CMP_NOMBRE_GRUPO_PRODUCTO")]
    public string? CmpNombreGrupoProducto { get; set; }
}
