using Microsoft.Extensions.Logging;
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
    private readonly ILogger<ConsultarIncentivosUseCase> _logger;

    public ConsultarIncentivosUseCase(
        IIncentivoPort incentivoPort,
        ILogger<ConsultarIncentivosUseCase> logger)
    {
        _incentivoPort = incentivoPort ?? throw new ArgumentNullException(nameof(incentivoPort));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IEnumerable<IncentivoInfo>> EjecutarAsync(int idCompania, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Consultando incentivos activos para IdCompania={IdCompania}", idCompania);
        return await _incentivoPort.ObtenerIncentivosActivosAsync(idCompania, cancellationToken);
    }

    public async Task<IncentivoInfo?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Consultando incentivo Id={Id}", id);
        return await _incentivoPort.ObtenerPorIdAsync(id, cancellationToken);
    }
}
