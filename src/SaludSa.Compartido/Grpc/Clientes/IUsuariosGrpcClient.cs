using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Interface del cliente gRPC para consumir el servicio de Usuarios
/// </summary>
public interface IUsuariosGrpcClient
{
    /// <summary>
    /// Obtiene un lugar por su ID
    /// </summary>
    Task<LugarRespuestaDto> ObtenerLugarPorIdAsync(Guid idLugar, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una zona por su ID
    /// </summary>
    Task<ZonaRespuestaDto> ObtenerZonaPorIdAsync(Guid idZona, CancellationToken cancellationToken = default);
}
