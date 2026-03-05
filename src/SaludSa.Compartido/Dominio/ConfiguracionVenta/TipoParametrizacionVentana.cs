namespace SaludSa.Compartido.Dominio.ConfiguracionVenta;

/// <summary>
/// Tipo de parametrización de ventana. Global, usable por cualquier microservicio.
/// </summary>
public enum TipoParametrizacionVentana
{
    /// <summary>
    /// Configuración genérica (JSON de configuración general).
    /// </summary>
    Generic = 0,

    /// <summary>
    /// Configuración de formulario (JSON de definición de formulario dinámico).
    /// </summary>
    Formulario = 1
}
