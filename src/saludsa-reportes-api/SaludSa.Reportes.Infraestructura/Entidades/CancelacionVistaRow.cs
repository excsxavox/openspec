using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de resultado del query de cancelaciones desde sl_rp_cancelaciones_automaticas y sl_rp_cancelaciones_retenidas.
/// Hereda de CancelacionBase para evitar duplicación; añade propiedades con nombres DTO (Estado, CmpPlanProducto, etc.).
/// Entidad keyless para proyección LINQ del reporte de cancelaciones.
/// </summary>
public class CancelacionVistaRow : CancelacionBase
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
