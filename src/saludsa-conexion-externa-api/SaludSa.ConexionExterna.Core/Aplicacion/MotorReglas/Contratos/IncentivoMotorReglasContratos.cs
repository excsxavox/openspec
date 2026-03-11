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
    /// Lista de validaciones por nivel (meta mínima, ganancia por venta, nivel).
    /// </summary>
    public List<ValidacionReglaDto> Validaciones { get; set; } = new();
}

/// <summary>
/// Validación por nivel para el cálculo del incentivo.
/// </summary>
public class ValidacionReglaDto
{
    /// <summary>
    /// Meta mínima de ventas para aplicar esta ganancia.
    /// </summary>
    public decimal Meta { get; set; }

    /// <summary>
    /// Ganancia (valor por venta) si se cumple la meta.
    /// </summary>
    public decimal Ganancia { get; set; }

    /// <summary>
    /// Nivel de la regla (ej. "Nivel 0", "Nivel 1", "Nivel 2").
    /// </summary>
    public string Nivel { get; set; } = string.Empty;
}

/// <summary>
/// Respuesta con el incentivo calculado por el Motor de Reglas (o cálculo local POC).
/// </summary>
public class CalcularIncentivoReglaRespuesta
{
    /// <summary>
    /// Valor del incentivo calculado.
    /// </summary>
    public decimal Incentivo { get; set; }
}
