namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO con las métricas de ventas para el dashboard
/// </summary>
public record MetricasVentasDto(
    /// <summary>
    /// Cantidad de ventas completadas hoy
    /// </summary>
    int VentasDelDia,
    
    /// <summary>
    /// Cantidad de ventas completadas esta semana
    /// </summary>
    int VentasDeLaSemana,
    
    /// <summary>
    /// Cantidad de ventas completadas este mes
    /// </summary>
    int VentasDelMes,
    
    /// <summary>
    /// Meta mensual de ventas
    /// </summary>
    int MetaMensual
);
