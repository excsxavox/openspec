using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Application.Puertos;

/// <summary>
/// Puerto de entrada para consultar el detalle de incentivos Internacional por persona ya agrupado
/// (un registro por idVendedor/idGerente con detallePorPlan y totales).
/// </summary>
public interface IConsultarDetalleIncentivosInternacionalPorPersonaUseCase
{
    /// <summary>
    /// Ejecuta la consulta por plan, agrupa por persona y devuelve una lista con un ítem por persona.
    /// </summary>
    Task<IEnumerable<DetalleIncentivosInternacionalPorPersonaInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default);
}
