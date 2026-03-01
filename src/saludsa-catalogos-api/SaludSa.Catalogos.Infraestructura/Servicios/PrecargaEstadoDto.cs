namespace SaludSa.Catalogos.Infraestructura.Servicios;

/// <summary>
/// Estado de la precarga guardado en Redis (clave affinity:precarga:estado).
/// Usado para que todos los pods compartan la misma fuente de verdad en el readiness.
/// </summary>
internal class PrecargaEstadoDto
{
    /// <summary>
    /// Fecha y hora de la última ejecución exitosa en formato ISO 8601 (UTC).
    /// </summary>
    public string UltimaEjecucionUtc { get; set; } = string.Empty;

    /// <summary>
    /// Indica si la última ejecución de precarga fue exitosa.
    /// </summary>
    public bool Exito { get; set; }
}
