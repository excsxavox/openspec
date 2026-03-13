using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Application.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de consulta de incentivos.
/// </summary>
public interface IConsultarIncentivosUseCase
{
    Task<IEnumerable<IncentivoInfo>> EjecutarAsync(int idCompania, CancellationToken cancellationToken = default);
    Task<IncentivoInfo?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default);
}
