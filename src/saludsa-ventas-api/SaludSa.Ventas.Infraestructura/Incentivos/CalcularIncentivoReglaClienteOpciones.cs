namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Opciones de configuración para el cliente del motor de reglas de incentivos (Conexión Externa).
/// </summary>
public class CalcularIncentivoReglaClienteOpciones
{
    /// <summary>Sección de configuración</summary>
    public const string Seccion = "Incentivos:ConexionExterna";

    /// <summary>URL base del servicio (ej. https://conexion-externa.ejemplo.com)</summary>
    public string BaseUrl { get; set; } = string.Empty;
}
