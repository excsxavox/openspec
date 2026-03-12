namespace Reportes.Aplicacion.Configuracion;

/// <summary>
/// Opciones de configuración para la integración con Power BI.
/// Se configura en la sección "PowerBi" de appsettings.json.
/// </summary>
public class PowerBiOpciones
{
    /// <summary>Nombre de la sección en appsettings.json.</summary>
    public const string SeccionNombre = "PowerBi";

    /// <summary>
    /// URL base de la API de Power BI REST.
    /// Valor por defecto configurado en appsettings.json: https://api.powerbi.com/
    /// </summary>
    public string ApiUrl { get; set; } = string.Empty;

    /// <summary>
    /// Scope de autenticación para Power BI.
    /// Valor por defecto configurado en appsettings.json: https://analysis.windows.net/powerbi/api/.default
    /// </summary>
    public string Scope { get; set; } = string.Empty;
}
