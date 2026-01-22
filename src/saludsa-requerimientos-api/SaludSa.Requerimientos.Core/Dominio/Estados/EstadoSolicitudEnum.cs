namespace SaludSa.Requerimientos.Core.Dominio.Estados;

/// <summary>
/// Enum que representa los estados posibles de una solicitud
/// </summary>
public enum EstadoSolicitudEnum
{
    /// <summary>
    /// Solicitud en proceso
    /// </summary>
    PROCESO = 1,

    /// <summary>
    /// Solicitud resuelta (implementado en otro hito)
    /// </summary>
    RESUELTO = 2
}
