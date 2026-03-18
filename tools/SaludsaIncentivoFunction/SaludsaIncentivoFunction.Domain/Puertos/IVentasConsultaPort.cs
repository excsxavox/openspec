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

    /// <summary>
    /// Detalle Internacional: por vendedor, total de puntos en el período (sin agrupación por mes).
    /// Puntos por IdPlan desde filtro.Parametros (Puntos_IdPlan_{idPlan} o Parametro=IdPlan, Valor=puntos).
    /// </summary>
    Task<IEnumerable<DetalleIncentivosInternacionalInfo>> ConsultarDetalleInternacionalAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default);

    /// <summary>
    /// Detalle Hunter: por vendedor (con/sin presupuesto) o por gerente (número de vendedores).
    /// Misma lógica de ventas que ResumenHunter; la forma de agregar depende de codigoPerfil y gerentesVendedores.
    /// </summary>
    Task<IEnumerable<DetalleIncentivosHunterInfo>> ConsultarDetalleHunterAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default);

    /// <summary>
    /// Detalle Internacional por persona y plan: una fila por (IdVendedor, IdPlan) con ventas cobradas, digitalizadas y puntos.
    /// Para reporte detalle por persona (DetalleIncentivosInternacionalPorPersona); orquestador suma TotalPuntosDigitalizadosPlan y llama regla una vez.
    /// </summary>
    Task<IEnumerable<DetalleIncentivosInternacionalPorPlanInfo>> ConsultarDetalleInternacionalPorPlanAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default);
}
