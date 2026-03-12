using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que consulta incentivos activos desde la base de datos de Ventas.
/// </summary>
public class ConsultarIncentivosUseCase : IConsultarIncentivosUseCase
{
    private readonly IIncentivoPort _incentivoPort;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ConsultarIncentivosUseCase(IIncentivoPort incentivoPort)
    {
        _incentivoPort = incentivoPort ?? throw new ArgumentNullException(nameof(incentivoPort));
    }

    /// <inheritdoc />
    public async Task<IEnumerable<IncentivoInfo>> EjecutarAsync(int idCompania, CancellationToken cancellationToken = default)
    {
        return await _incentivoPort.ObtenerIncentivosActivosAsync(idCompania, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IncentivoInfo?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _incentivoPort.ObtenerPorIdAsync(id, cancellationToken);
    }
}
