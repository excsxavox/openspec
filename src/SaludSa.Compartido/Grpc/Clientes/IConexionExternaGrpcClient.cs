using SaludSa.Compartido.Grpc.ConexionExterna;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Interface del cliente gRPC para consumir el servicio de Conexión Externa
/// </summary>
public interface IConexionExternaGrpcClient
{
    /// <summary>
    /// Obtiene los dependientes de un contrato desde Affinity API
    /// </summary>
    /// <param name="numeroCertificado">Número de certificado del documento</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de dependientes</returns>
    Task<ObtenerDependientesResponse> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los pagos e instalmentos de un contrato desde Affinity API
    /// </summary>
    /// <param name="idContrato">ID del contrato (número de contrato)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con datos de pagos e instalmentos</returns>
    Task<ObtenerPagosInstalmentosResponse> ObtenerPagosInstalmentosAsync(
        string idContrato,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los productos de requerimiento desde Affinity API
    /// </summary>
    /// <param name="idCompania">ID de compañía (Affinity Company ID)</param>
    /// <param name="identificacion">Identificación del cliente</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con lista de productos de requerimiento</returns>
    Task<ObtenerProductosRequerimientoResponse> ObtenerProductosRequerimientoAsync(
        string idCompania,
        string identificacion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Genera un requerimiento en Affinity API
    /// </summary>
    /// <param name="companyId">ID de compañía (Affinity Company ID)</param>
    /// <param name="identificacion">Identificación del cliente</param>
    /// <param name="clientId">ID del cliente (Affinity Client ID)</param>
    /// <param name="typeRequirementId">ID del tipo de requerimiento</param>
    /// <param name="requesterTypeId">ID del tipo de solicitante</param>
    /// <param name="contractId">ID del contrato</param>
    /// <param name="relationshipRequester">Relación del solicitante con el titular</param>
    /// <param name="requesterName">Nombre del solicitante</param>
    /// <param name="contactPhone">Teléfono de contacto</param>
    /// <param name="observation">Observaciones (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta gRPC con datos del requerimiento generado</returns>
    Task<GenerarRequerimientoResponse> GenerarRequerimientoAsync(
        string companyId,
        string identificacion,
        string clientId,
        string typeRequirementId,
        string requesterTypeId,
        string contractId,
        string relationshipRequester,
        string requesterName,
        string contactPhone,
        string observation,
        CancellationToken cancellationToken = default);
}
