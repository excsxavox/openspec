namespace SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;

/// <summary>
/// Solicitud para calcular el incentivo mediante el Motor de Reglas.
/// Los parámetros se reciben como diccionario (clave = nombre del parámetro, valor = valor como string).
/// </summary>
public class CalcularIncentivoReglaRequest
{
    /// <summary>
    /// Parámetros de la regla: clave = ParametroRegla (BD), valor = valor obtenido (ej. "ventas" -> "25").
    /// </summary>
    public Dictionary<string, object?> ParametrosRegla { get; set; } = new();

    /// <summary>
    /// Cuerpo JSON a enviar tal cual al API del Motor de Reglas (objeto data).
    /// Si está definido, se usa como body de la petición HTTP en lugar de armar un body desde ParametrosRegla.
    /// </summary>
    public string? DataJson { get; set; }

    /// <summary>Valor para el header x-stageCode (prioridad sobre opciones).</summary>
    public string? XStageCode { get; set; }

    /// <summary>Valor para el header x-plan (prioridad sobre opciones).</summary>
    public string? XPlan { get; set; }
}

/// <summary>
/// Respuesta del Motor de Reglas: resultado crudo del API y/o incentivo calculado.
/// </summary>
public class CalcularIncentivoReglaRespuesta
{
    /// <summary>
    /// Valor del incentivo calculado (stub local o extraído del resultado).
    /// </summary>
    public decimal Incentivo { get; set; }

    /// <summary>
    /// Respuesta del API tal cual (JSON). Se devuelve tal cual al llamador gRPC.
    /// </summary>
    public string ResultadoJson { get; set; } = "{}";
}
