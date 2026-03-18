using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Application.Puertos;

/// <summary>
/// Puerto de entrada para consultar el detalle de incentivos Internacional por persona y plan (para reporte DetalleIncentivosInternacionalPorPersona).
/// </summary>
public interface IConsultarDetalleIncentivosInternacionalPorPlanUseCase
{
    /// <summary>
    /// Ejecuta la consulta y devuelve filas por (IdVendedor, IdPlan) con métricas y puntos.
    /// </summary>
    Task<IEnumerable<DetalleIncentivosInternacionalPorPlanInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);
}
