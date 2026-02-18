using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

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
    /// <returns>Lista de dependientes o lista vacía si no hay dependientes o hay error</returns>
    Task<List<DependienteExternoDto>> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los pagos e instalmentos de un contrato desde Affinity API
    /// </summary>
    /// <param name="idContrato">ID del contrato (número de contrato)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Datos de pagos e instalmentos o null si hay error</returns>
    Task<PagosInstalmentosExternoDto?> ObtenerPagosInstalmentosAsync(
        string idContrato,
        CancellationToken cancellationToken = default);
}
