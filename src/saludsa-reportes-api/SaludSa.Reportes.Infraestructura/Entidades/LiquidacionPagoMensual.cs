using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de la tabla sl_rp_liquidacion_pagos_mensuales.
/// Se agrupa por FechaAnioMes, IdSponsor, IdPlanProducto y se suman cantidades por TipoPago para el reporte.
/// </summary>
public class LiquidacionPagoMensual
{
    [Column("FECHA_ANIO_MES")]
    public string? FechaAnioMes { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("TIPO_PAGO")]
    public string? TipoPago { get; set; }

    [Column("CANTIDAD")]
    public long? Cantidad { get; set; }
}
