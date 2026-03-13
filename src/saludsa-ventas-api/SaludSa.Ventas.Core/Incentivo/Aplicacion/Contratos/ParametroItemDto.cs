namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Item de la lista "parametros" enviada a la API o al motor de reglas (Valor, Parametro, TipoParametro, CalculoExtra).
/// </summary>
public class ParametroItemDto
{
    /// <summary>Valor del parámetro</summary>
    public string Valor { get; set; } = string.Empty;

    /// <summary>Nombre o identificador del parámetro</summary>
    public string Parametro { get; set; } = string.Empty;

    /// <summary>Tipo del parámetro (ej. int, string)</summary>
    public string? TipoParametro { get; set; }

    /// <summary>JSON opcional para cálculo extra</summary>
    public string? CalculoExtra { get; set; }
}
