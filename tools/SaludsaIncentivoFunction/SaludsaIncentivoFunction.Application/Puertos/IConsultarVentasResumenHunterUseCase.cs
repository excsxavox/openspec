using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Application.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de consulta de resumen de ventas Hunter (por tipo de plan: Titular Solo / Titular+Familia).
/// </summary>
public interface IConsultarVentasResumenHunterUseCase
{
    /// <summary>
    /// Ejecuta la consulta y devuelve por vendedor: ventas Titular Solo, Titular+Familia y total.
    /// </summary>
    Task<IEnumerable<VentaResumenHunterInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default);
}
