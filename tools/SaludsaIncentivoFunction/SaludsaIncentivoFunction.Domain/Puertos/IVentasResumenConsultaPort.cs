using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Domain.Puertos;

/// <summary>
/// Puerto de salida: resumen de ventas agrupado por año, mes y vendedor (factores por plan).
/// </summary>
public interface IVentasResumenConsultaPort
{
    /// <summary>
    /// Consulta resumen granular y lo agrupa por año, mes y vendedor.
    /// </summary>
    Task<IEnumerable<VentaResumenInfo>> ConsultarResumenAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);
}
