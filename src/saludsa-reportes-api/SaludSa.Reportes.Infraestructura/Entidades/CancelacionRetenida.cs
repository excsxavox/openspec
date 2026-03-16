using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad keyless para la tabla sl_rp_cancelaciones_retenidas (reporte de cancelaciones).
/// Estructura: FECHA_COBERTURA_DESDE, FECHA_COBERTURA_HASTA, AMOSTRAR AS ESTADO (igual que el query de referencia).
/// </summary>
[Table("sl_rp_cancelaciones_retenidas")]
public class CancelacionRetenida : CancelacionBase
{
    /// <summary>
    /// Fecha cobertura desde (columna FECHA_COBERTURA_DESDE).
    /// </summary>
    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    /// <summary>
    /// Fecha cobertura hasta (columna FECHA_COBERTURA_HASTA).
    /// </summary>
    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    /// <summary>
    /// Valor mostrado como estado (columna AMOSTRAR en BD, se expone como ESTADO en el reporte).
    /// </summary>
    [Column("AMOSTRAR")]
    public string? Amostrar { get; set; }
}
