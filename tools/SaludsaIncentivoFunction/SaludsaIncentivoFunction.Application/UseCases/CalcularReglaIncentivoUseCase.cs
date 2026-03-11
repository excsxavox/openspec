using Microsoft.Extensions.Logging;
using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que calcula el incentivo enviando parámetros al Motor de Reglas
/// a través de conexion-externa-api vía gRPC.
/// </summary>
public class CalcularReglaIncentivoUseCase : ICalcularReglaIncentivoUseCase
{
    private readonly ICalcularReglaIncentivoPort _calcularReglaIncentivoPort;
    private readonly ILogger<CalcularReglaIncentivoUseCase> _logger;

    public CalcularReglaIncentivoUseCase(
        ICalcularReglaIncentivoPort calcularReglaIncentivoPort,
        ILogger<CalcularReglaIncentivoUseCase> logger)
    {
        _calcularReglaIncentivoPort = calcularReglaIncentivoPort
            ?? throw new ArgumentNullException(nameof(calcularReglaIncentivoPort));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<decimal> EjecutarAsync(
        Dictionary<string, string> parametrosRegla,
        IEnumerable<ValidacionReglaItem> validaciones,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[Incentivos] CalcularReglaIncentivoUseCase: calculando incentivo con {Count} validaciones",
            validaciones?.Count() ?? 0);

        var incentivo = await _calcularReglaIncentivoPort
            .CalcularAsync(parametrosRegla, validaciones ?? Enumerable.Empty<ValidacionReglaItem>(), cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation(
            "[Incentivos] CalcularReglaIncentivoUseCase: incentivo={Incentivo}", incentivo);

        return incentivo;
    }
}
