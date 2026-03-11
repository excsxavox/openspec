namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Solicitud enviada al motor de reglas para calcular el incentivo.
/// </summary>
public class CalcularReglaRequest
{
    /// <summary>Parámetros de entrada para la regla (mapeados desde la respuesta de la API)</summary>
    public IReadOnlyDictionary<string, object?> ParametrosRegla { get; set; } = new Dictionary<string, object?>();

    /// <summary>Lista de parámetros (Tipo REGLA) con Valor, Parametro, TipoParametro, CalculoExtra</summary>
    public IReadOnlyList<ParametroItemDto> Parametros { get; set; } = new List<ParametroItemDto>();

    /// <summary>Valor para el header x-stageCode en el Motor de Reglas</summary>
    public string? XStageCode { get; set; }

    /// <summary>Valor para el header x-plan en el Motor de Reglas</summary>
    public string? XPlan { get; set; }
}
