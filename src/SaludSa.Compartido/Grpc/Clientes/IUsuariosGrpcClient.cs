using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Interface del cliente gRPC para consumir el servicio de Usuarios
/// </summary>
public interface IUsuariosGrpcClient
{
    /// <summary>
    /// Obtiene el IdAffinity, IdCodigoRol, CodigoRol y NombreCompania de CompaniaNegocio por IdTenant
    /// </summary>
    /// <param name="idTenant">IdTenant de CompaniaNegocio (viene del claim id_compania del token)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (IdAffinity, Encontrado, IdCodigoRol, CodigoRol, NombreCompania). Los valores serán null si no se encuentra o no tienen valor.</returns>
    Task<(int? IdAffinity, bool Encontrado, Guid? IdCodigoRol, string? CodigoRol, string? NombreCompania)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idTenant,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene un lugar por su ID
    /// </summary>
    Task<LugarRespuestaDto> ObtenerLugarPorIdAsync(Guid idLugar, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una zona por su ID
    /// </summary>
    Task<ZonaRespuestaDto> ObtenerZonaPorIdAsync(Guid idZona, CancellationToken cancellationToken = default);
}
