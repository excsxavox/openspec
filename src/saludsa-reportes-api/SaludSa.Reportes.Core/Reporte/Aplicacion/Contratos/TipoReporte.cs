namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Tipos de reportes disponibles para exportación
/// </summary>
public enum TipoReporte
{
    /// <summary>
    /// Reporte de Ventas
    /// </summary>
    Ventas,

    /// <summary>
    /// Reporte Total
    /// </summary>
    Totales,

    /// <summary>
    /// Reporte de Cancelaciones
    /// </summary>
    Cancelaciones,

    /// <summary>
    /// Reporte de Ventas y Desempeño
    /// </summary>
    VentasDesempeno,

    /// <summary>
    /// Reporte de Cuotas Cobradas
    /// </summary>
    CuotasCobradas,

    /// <summary>
    /// Reporte de Alertas - Re-ventas
    /// </summary>
    AlertasReventas,

    /// <summary>
    /// Reporte de Alertas - Cancelaciones Cuota 0 y 1
    /// </summary>
    AlertasCancelacionesCuota01,

    /// <summary>
    /// Reporte de Alertas - Cancelaciones por Vendedor
    /// </summary>
    AlertasCancelacionesVendedor,

    /// <summary>
    /// Reporte de Alertas - Devoluciones
    /// </summary>
    AlertasDevoluciones,

    /// <summary>
    /// Reporte de Movimiento de Agencias
    /// </summary>
    MovimientoAgencias
}


