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
}
