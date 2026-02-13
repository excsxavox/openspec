using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_metricas_pagos
/// </summary>
[Table("sl_rp_metricas_pagos")]
public class MetricaPago
{
    /// <summary>
    /// Identificador único del cliente-plan-producto (clave foránea al contrato)
    /// </summary>
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    /// <summary>
    /// Cantidad de cuotas cobradas del contrato
    /// </summary>
    [Column("CUOTAS_COBRADAS")]
    public long? CuotasCobradas { get; set; }

    /// <summary>
    /// Cantidad de cuotas devueltas del contrato
    /// </summary>
    [Column("CUOTAS_DEVUELTAS")]
    public long? CuotasDevueltas { get; set; }

    /// <summary>
    /// Fecha real del primer pago realizado
    /// </summary>
    [Column("FECHA_REAL_PRIMER_PAGO")]
    public DateTime? FechaRealPrimerPago { get; set; }

    /// <summary>
    /// Fecha real del último pago realizado
    /// </summary>
    [Column("FECHA_REAL_ULTIMO_PAGO")]
    public DateTime? FechaRealUltimoPago { get; set; }

    /// <summary>
    /// Fecha en que se cargó el registro en el sistema
    /// </summary>
    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}

