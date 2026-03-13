using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Domain.Puertos;

/// <summary>
/// Puerto de salida para consultas de ventas.
/// </summary>
public interface IVentasConsultaPort
{
    Task<IEnumerable<VentaResumenInfo>> ConsultarResumenAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default);

    /// <summary>
    /// Resumen Hunter: por vendedor, ventas Titular Solo, Titular+Familia y total.
    /// Los IdPlan se obtienen de filtro.Parametros (IdPlanTitularSolo, IdPlanTitularFamilia).
    /// </summary>
    Task<IEnumerable<VentaResumenHunterInfo>> ConsultarResumenHunterAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default);
}
