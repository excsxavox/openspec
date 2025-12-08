namespace SaludSa.Compartido.Infraestructura.Conexiones;

/// <summary>
/// Opciones de configuración para conexión a base de datos SQL Server / Azure SQL
/// </summary>
public class OpcionesConexionSql
{
    /// <summary>
    /// Cadena de conexión completa
    /// </summary>
    public string CadenaConexion { get; set; } = string.Empty;

    /// <summary>
    /// Timeout de comando en segundos (default: 30)
    /// </summary>
    public int TimeoutComando { get; set; } = 30;

    /// <summary>
    /// Si es true, usa Managed Identity de Azure
    /// </summary>
    public bool UsarManagedIdentity { get; set; } = false;

    /// <summary>
    /// Máximo número de reintentos en caso de error transient
    /// </summary>
    public int MaximoReintentos { get; set; } = 3;

    /// <summary>
    /// Habilitar pooling de conexiones
    /// </summary>
    public bool HabilitarPooling { get; set; } = true;

    /// <summary>
    /// Tamaño mínimo del pool de conexiones
    /// </summary>
    public int TamanoMinimoPool { get; set; } = 5;

    /// <summary>
    /// Tamaño máximo del pool de conexiones
    /// </summary>
    public int TamanoMaximoPool { get; set; } = 100;
}
