using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de cálculo de incentivo por regla del Motor de Reglas.
/// </summary>
public interface ICalcularReglaIncentivoUseCase
{
    /// <summary>
    /// Ejecuta el cálculo del incentivo vía Motor de Reglas (a través de conexion-externa-api).
    /// </summary>
    /// <param name="parametrosRegla">Parámetros de la regla (ej. "ventas" -> "25").</param>
    /// <param name="validaciones">Validaciones por nivel.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Valor del incentivo calculado.</returns>
    Task<decimal> EjecutarAsync(
        Dictionary<string, string> parametrosRegla,
        IEnumerable<ValidacionReglaItem> validaciones,
        CancellationToken cancellationToken = default);
}
