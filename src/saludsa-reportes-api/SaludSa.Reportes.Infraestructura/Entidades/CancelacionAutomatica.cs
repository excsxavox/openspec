using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad keyless para la tabla sl_rp_cancelaciones_automaticas (reporte de cancelaciones).
/// Estructura: FECHA_VIGENCIA, ESTADO (igual que el query de referencia).
/// </summary>
[Table("sl_rp_cancelaciones_automaticas")]
public class CancelacionAutomatica : CancelacionBase
{
    /// <summary>
    /// Fecha de vigencia (columna FECHA_VIGENCIA en sl_rp_cancelaciones_automaticas).
    /// </summary>
    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }

    /// <summary>
    /// Estado (columna ESTADO en sl_rp_cancelaciones_automaticas).
    /// </summary>
    [Column("ESTADO")]
    public string? Estado { get; set; }
}
