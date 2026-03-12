namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// DTO que representa el mapeo entre un parámetro de la API y un parámetro de la regla.
/// </summary>
public class MapeoApiReglaDto
{
    /// <summary>Nombre del parámetro en la respuesta de la API (ej. totalVentas)</summary>
    public string ParametroApi { get; set; } = string.Empty;

    /// <summary>Nombre del parámetro esperado por la regla (ej. ventas)</summary>
    public string ParametroRegla { get; set; } = string.Empty;
}
