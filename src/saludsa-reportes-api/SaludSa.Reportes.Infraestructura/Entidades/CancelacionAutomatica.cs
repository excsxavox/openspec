using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad keyless para la tabla sl_rp_cancelaciones_automaticas (reporte de cancelaciones).
/// </summary>
[Table("sl_rp_cancelaciones_automaticas")]
public class CancelacionAutomatica : CancelacionBase
{
}
