namespace SaludSa.Requerimientos.Core.Dominio.Estados;

/// <summary>
/// Estado que representa una solicitud en proceso
/// </summary>
public class EstadoProcesoState : ISolicitudState
{
    private const string CodigoCatalogoProceso = "PROCESO";

    /// <summary>
    /// Retorna el código del catálogo para el estado "PROCESO"
    /// </summary>
    /// <returns>Código del catálogo: "PROCESO"</returns>
    public string CodigoCatalogo()
    {
        return CodigoCatalogoProceso;
    }

    /// <summary>
    /// Retorna el enum que representa el estado PROCESO
    /// </summary>
    /// <returns>EstadoSolicitudEnum.PROCESO</returns>
    public EstadoSolicitudEnum ObtenerEnum()
    {
        return EstadoSolicitudEnum.PROCESO;
    }

    /// <summary>
    /// Indica si la solicitud puede ser modificada en este estado
    /// </summary>
    /// <returns>true - Las solicitudes en proceso pueden ser modificadas</returns>
    public bool PuedeModificar()
    {
        return true;
    }
}
