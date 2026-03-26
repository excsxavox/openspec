using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para crear una solicitud de asistencia en CustomerSupport API (POST api/CustomerSupport/assistanceRequest) vía Conexión Externa gRPC.
/// </summary>
public interface IServicioCrearSolicitudAsistenciaCustomerSupport
{
    /// <summary>
    /// Crea una solicitud de asistencia con contract_id, request_type_id y user_id.
    /// </summary>
    /// <param name="contractId">ID del contrato.</param>
    /// <param name="requestTypeId">ID del tipo de solicitud.</param>
    /// <param name="userId">ID del usuario.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta tipada con status, data (customer_service_id), error y message, o null si hay error o datos inválidos.</returns>
    Task<CrearSolicitudAsistenciaResponse?> CrearSolicitudAsistenciaAsync(
        int contractId,
        int requestTypeId,
        int userId,
        CancellationToken cancellationToken = default);
}
