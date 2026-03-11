namespace SaludSa.IncentivoFunction.Domain.Puertos;

/// <summary>
/// Puerto de salida para calcular el incentivo via Motor de Reglas (a través de conexion-externa-api por gRPC).
/// </summary>
public interface ICalcularReglaIncentivoPort
{
    /// <summary>
    /// Calcula el incentivo enviando parámetros y validaciones al Motor de Reglas via gRPC.
    /// </summary>
    /// <param name="parametrosRegla">Parámetros de la regla (ej. "ventas" -> "25").</param>
    /// <param name="validaciones">Validaciones por nivel con meta, ganancia y nivel.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Valor del incentivo calculado.</returns>
    Task<decimal> CalcularAsync(
        Dictionary<string, string> parametrosRegla,
        IEnumerable<ValidacionReglaItem> validaciones,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Validación por nivel para el cálculo del incentivo.
/// </summary>
public class ValidacionReglaItem
{
    public decimal Meta { get; init; }
    public decimal Ganancia { get; init; }
    public string Nivel { get; init; } = string.Empty;
}
