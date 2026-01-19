using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_metricas_pagos
/// </summary>
[Table("sl_rp_metricas_pagos")]
public class MetricaPago
{
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("CUOTAS_COBRADAS")]
    public long? CuotasCobradas { get; set; }

    [Column("CUOTAS_DEVUELTAS")]
    public long? CuotasDevueltas { get; set; }

    [Column("FECHA_REAL_PRIMER_PAGO")]
    public DateTime? FechaRealPrimerPago { get; set; }

    [Column("FECHA_REAL_ULTIMO_PAGO")]
    public DateTime? FechaRealUltimoPago { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}

