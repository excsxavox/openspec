namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// DTO con la parametrización completa de un incentivo (API, Regla, mapeos y parámetros).
/// </summary>
public class ParametrizacionIncentivoDto
{
    /// <summary>Identificador del incentivo</summary>
    public Guid IdIncentivo { get; set; }

    /// <summary>Ruta relativa de la API HTTP del incentivo, si aplica.</summary>
    public string ApiRuta { get; set; } = string.Empty;

    /// <summary>Tipo de API: query, mutation u otro</summary>
    public string ApiTipo { get; set; } = string.Empty;

    /// <summary>Query o mutation GraphQL (cuando ApiTipo es query/mutation)</summary>
    public string? ApiQuery { get; set; }

    /// <summary>Nombres de parámetros de entrada de la API, separados por coma</summary>
    public string ApiParametrosEntrada { get; set; } = string.Empty;

    /// <summary>Nombres de parámetros de salida de la API, separados por coma</summary>
    public string ApiParametrosSalida { get; set; } = string.Empty;

    /// <summary>JSON con parámetros de salida de la regla (ej. {"incentivo": "number"})</summary>
    public string ReglaParametrosSalida { get; set; } = string.Empty;

    /// <summary>Valor para el header x-stageCode en el Motor de Reglas (desde Regla.XStageCode)</summary>
    public string? XStageCode { get; set; }

    /// <summary>
    /// Código asociado a la regla (Regla.XPlan): p. ej. si contiene <c>COMISION_EJECUTIVO</c>, el resumen mensual por ventas usa el motor
    /// solo en filas vendedor. No se reenvía como header x-plan al API del motor (plan por configuración en Conexión Externa).
    /// </summary>
    public string? XPlan { get; set; }

    /// <summary>Mapeo entre parámetros de la API y parámetros de la regla</summary>
    public List<MapeoApiReglaDto> MapeoApiRegla { get; set; } = new();

    /// <summary>Parámetros del incentivo (metas, ganancias, vigencia)</summary>
    public List<ParametroIncentivoDto> Parametros { get; set; } = new();
}
