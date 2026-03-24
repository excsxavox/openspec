using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Domain.Puertos;

/// <summary>
/// Puerto de salida: detalle de incentivos Internacional (puntos por vendedor/plan y cobranzas).
/// </summary>
public interface IVentasInternacionalConsultaPort
{
    /// <summary>
    /// Detalle Internacional agregado por vendedor (total puntos en el período).
    /// </summary>
    Task<IEnumerable<DetalleIncentivosInternacionalInfo>> ConsultarDetalleInternacionalAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle por persona y plan (una fila por IdVendedor e IdPlan).
    /// </summary>
    Task<IEnumerable<DetalleIncentivosInternacionalPorPlanInfo>> ConsultarDetalleInternacionalPorPlanAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle Internacional con la misma lógica de puntos que <see cref="ConsultarDetalleInternacionalAsync"/>,
    /// agrupado por mes calendario (imputación por <c>FechaVenta</c> o <c>CmpFechaPagada</c> según el tramo).
    /// </summary>
    Task<IEnumerable<DetalleIncentivosInternacionalPorMesInfo>> ConsultarDetalleInternacionalPorMesAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);
}
