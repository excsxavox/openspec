using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Application.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de consulta de resumen de ventas.
/// </summary>
public interface IConsultarVentasResumenUseCase
{
    Task<IEnumerable<VentaResumenInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default);
}
