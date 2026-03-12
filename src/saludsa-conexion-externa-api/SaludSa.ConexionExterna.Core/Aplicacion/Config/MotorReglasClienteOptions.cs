namespace SaludSa.ConexionExterna.Core.Aplicacion.Config;

/// <summary>
/// Opciones de configuración para el Motor de Reglas Nexsa (API ExecuteStage).
/// Si BaseUrl está vacía, el incentivo se calcula localmente (POC stub).
/// </summary>
public class MotorReglasClienteOptions
{
    /// <summary>
    /// URL base del Motor de Reglas (ej. https://pruebas2gestorreglasipbc-xxx.azurewebsites.net).
    /// Sin barra final. Si está vacía, se calcula el incentivo localmente.
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Código del query string (ej. Nexsa). Por defecto "Nexsa".
    /// </summary>
    public string Code { get; set; } = "Nexsa";

    /// <summary>
    /// Código del plan para el header x-plan (ej. DUMMY).
    /// </summary>
    public string PlanCodigo { get; set; } = "DUMMY";

    /// <summary>
    /// Versión del plan para el header x-plan (ej. 31).
    /// </summary>
    public int PlanVersion { get; set; } = 31;

    /// <summary>
    /// Código de etapa para el header x-stageCode (ej. INC_VEN_ELEGIBLES).
    /// </summary>
    public string StageCode { get; set; } = "INC_VEN_ELEGIBLES";

    /// <summary>
    /// Token Bearer para Authorization. Opcional.
    /// </summary>
    public string BearerToken { get; set; } = string.Empty;

    /// <summary>
    /// Código de producto por defecto en VentasNexsa (ej. FP).
    /// </summary>
    public string CodigoProductoNexsaPorDefecto { get; set; } = "FP";

    /// <summary>
    /// Valor por defecto para PrimeraCuotaPagadaNexsa.
    /// </summary>
    public bool PrimeraCuotaPagadaNexsaPorDefecto { get; set; } = true;

    /// <summary>
    /// Valor por defecto para VentaDigitalizadaNexsa.
    /// </summary>
    public bool VentaDigitalizadaNexsaPorDefecto { get; set; } = true;

    /// <summary>
    /// Valor por defecto para VentaFinalizadaNexsa.
    /// </summary>
    public bool VentaFinalizadaNexsaPorDefecto { get; set; } = true;
}
