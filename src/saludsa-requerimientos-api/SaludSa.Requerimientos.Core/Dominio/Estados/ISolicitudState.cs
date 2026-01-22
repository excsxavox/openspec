namespace SaludSa.Requerimientos.Core.Dominio.Estados;

/// <summary>
/// Interfaz que define el contrato para los estados de una solicitud
/// Implementa el patrón State para manejar el comportamiento según el estado
/// </summary>
public interface ISolicitudState
{
    /// <summary>
    /// Obtiene el código del catálogo que representa este estado
    /// </summary>
    /// <returns>Código del catálogo (ej: "PROCESO", "RESUELTO")</returns>
    string CodigoCatalogo();

    /// <summary>
    /// Obtiene el enum que representa este estado
    /// </summary>
    /// <returns>Valor del enum EstadoSolicitudEnum</returns>
    EstadoSolicitudEnum ObtenerEnum();
}
