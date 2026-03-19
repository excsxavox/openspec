using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad para la tabla sl_rp_liquidacion_pagos_mensuales_segundo_pago_desglose.
/// Consulta vía LINQ/EF con filtros (CMP_FECHA_PAGADA, PRIMER_PAGO = 0) y GroupBy para el reporte de facturación.
/// </summary>
public class LiquidacionPagosMensualesSegundoPagoDesglose : LiquidacionDesgloseFacturacionComun
{
    [Column("PRIMER_PAGO")]
    public int? PrimerPago { get; set; }
}
