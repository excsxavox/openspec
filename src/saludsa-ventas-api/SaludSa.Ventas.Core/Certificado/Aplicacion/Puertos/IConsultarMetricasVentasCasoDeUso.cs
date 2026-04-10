using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar las métricas básicas de ventas del vendedor (día, semana, mes y meta).
/// </summary>
public interface IConsultarMetricasVentasCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de métricas de ventas para un vendedor.
    /// </summary>
    /// <param name="idVendedor">Identificador del vendedor.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Métricas agregadas para el dashboard.</returns>
    Task<MetricasVentasDto> EjecutarAsync(Guid idVendedor, CancellationToken cancellationToken = default);
}
