using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Domain.Puertos;

/// <summary>
/// Puerto de salida: consultas de incentivos Hunter (resumen y detalle por plan titular).
/// </summary>
public interface IVentasHunterConsultaPort
{
    /// <summary>
    /// Resumen Hunter: por vendedor, ventas Titular Solo, Titular+Familia y total.
    /// </summary>
    Task<IEnumerable<VentaResumenHunterInfo>> ConsultarResumenHunterAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle Hunter: por vendedor o por gerente según zonificación.
    /// </summary>
    Task<IEnumerable<DetalleIncentivosHunterInfo>> ConsultarDetalleHunterAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);
}
