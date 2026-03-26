namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener incidentes de un cliente desde CustomerSupport API (vía Conexión Externa gRPC)
/// </summary>
public interface IServicioIncidentesCustomerSupport
{
    /// <summary>
    /// Obtiene los incidentes de un cliente desde CustomerSupport API
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de incidentes o lista vacía si no hay incidentes o hay error</returns>
    Task<List<IncidenteExternoDto>> ObtenerIncidentesAsync(
        string idCliente,
        CancellationToken cancellationToken = default);
}
