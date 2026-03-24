using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Application.Puertos;

/// <summary>
/// Puerto de entrada para consultar incentivos Internacional agrupados por mes calendario (resumen mensual con puntos nuevos).
/// </summary>
public interface IConsultarDetalleIncentivosInternacionalPorMesUseCase
{
    /// <summary>
    /// Obtiene filas por año, mes y vendedor/gerente con puntos calculados como el detalle agregado.
    /// </summary>
    Task<IEnumerable<DetalleIncentivosInternacionalPorMesInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);
}
