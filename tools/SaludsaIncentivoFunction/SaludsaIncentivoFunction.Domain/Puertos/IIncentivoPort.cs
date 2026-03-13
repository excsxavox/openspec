using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Domain.Puertos;

/// <summary>
/// Puerto de salida para acceso a datos de incentivos.
/// </summary>
public interface IIncentivoPort
{
    Task<IEnumerable<IncentivoInfo>> ObtenerIncentivosActivosAsync(int idCompania, CancellationToken cancellationToken = default);
    Task<IncentivoInfo?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default);
}
