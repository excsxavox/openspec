using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Application.Puertos;

/// <summary>
/// Puerto de entrada para consultar el detalle de incentivos Internacional (total de puntos por vendedor, sin agrupación por mes).
/// </summary>
public interface IConsultarDetalleIncentivosInternacionalUseCase
{
    /// <summary>
    /// Ejecuta la consulta y devuelve por vendedor el total de puntos en el período.
    /// </summary>
    Task<IEnumerable<DetalleIncentivosInternacionalInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);
}
