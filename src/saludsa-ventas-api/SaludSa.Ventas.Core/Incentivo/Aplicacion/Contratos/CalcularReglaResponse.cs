namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Respuesta del motor de reglas con el resultado del cálculo de incentivo.
/// </summary>
public class CalcularReglaResponse
{
    /// <summary>Claves y valores de salida de la regla (ej. incentivo: 40)</summary>
    public IReadOnlyDictionary<string, object?> Resultado { get; set; } = new Dictionary<string, object?>();
}
