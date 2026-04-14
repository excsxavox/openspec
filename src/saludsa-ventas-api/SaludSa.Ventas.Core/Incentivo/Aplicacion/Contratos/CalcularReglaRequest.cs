namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Solicitud enviada al motor de reglas para calcular el incentivo.
/// </summary>
public class CalcularReglaRequest
{
    /// <summary>Parámetros de entrada para la regla (mapeados desde la respuesta de la API)</summary>
    public IReadOnlyDictionary<string, object?> ParametrosRegla { get; set; } = new Dictionary<string, object?>();

    /// <summary>
    /// Si tiene entradas, define el cuerpo <c>parametros</c> del JSON hacia el motor como objeto (p. ej. listas
    /// <c>cantidad</c> y <c>valorMonetario</c> para incentivos por puntos). Tiene prioridad sobre
    /// <see cref="ParametrosListaMotor"/> y <see cref="Parametros"/>.
    /// </summary>
    public IReadOnlyDictionary<string, object?>? ParametrosMotorObjeto { get; set; }

    /// <summary>
    /// Cuando tiene elementos, el JSON enviado al motor usa <c>parametros</c> como arreglo de objetos
    /// (<see cref="ParametroMotorListaItemDto"/>); en caso contrario se arma un objeto clave-valor desde <see cref="Parametros"/>.
    /// </summary>
    public IReadOnlyList<ParametroMotorListaItemDto>? ParametrosListaMotor { get; set; }

    /// <summary>Lista de parámetros (Tipo REGLA) con Valor, Parametro, TipoParametro, CalculoExtra</summary>
    public IReadOnlyList<ParametroItemDto> Parametros { get; set; } = new List<ParametroItemDto>();

    /// <summary>Valor para el header x-stageCode en el Motor de Reglas</summary>
    public string? XStageCode { get; set; }

    /// <summary>
    /// Obsoleto para el envío al motor: Conexión Externa usa el plan por configuración (<c>MotorReglas:PlanCodigo</c> / versión).
    /// En resumen mensual por ventas, el valor de regla en BD con este nombre se interpreta en aplicación (p. ej. contiene COMISION_EJECUTIVO).
    /// </summary>
    public string? XPlan { get; set; }
}
