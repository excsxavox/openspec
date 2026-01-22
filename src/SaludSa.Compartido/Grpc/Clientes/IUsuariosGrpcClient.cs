namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Interface del cliente gRPC para consumir el servicio de Usuarios
/// </summary>
public interface IUsuariosGrpcClient
{
    /// <summary>
    /// Obtiene el IdAffinity de CompaniaNegocio por IdCompania
    /// </summary>
    /// <param name="idCompania">IdCompania de la venta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (IdAffinity, Encontrado). IdAffinity será null si no se encuentra o no tiene valor.</returns>
    Task<(int? IdAffinity, bool Encontrado)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);
}
