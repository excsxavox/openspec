using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Interface del cliente gRPC para consumir el servicio de Usuarios
/// </summary>
public interface IUsuariosGrpcClient
{
    /// <summary>
    /// Obtiene el IdAffinity, nombre y logo de CompaniaNegocio por IdCompania (IdTenant) mediante gRPC.
    /// </summary>
    /// <param name="idCompania">IdCompania/IdTenant (viene del token o de la venta)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (IdAffinity, Encontrado, NombreCompania, LogoUrl). IdAffinity será null si no se encuentra. NombreCompania y LogoUrl provienen de la tabla Companias. LogoUrl es la URL del blob para obtener la imagen del logo.</returns>
    Task<(int? IdAffinity, bool Encontrado, string? NombreCompania, string? LogoUrl)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene el LogoUrl y NombreCompania de CompaniaNegocio por IdAffinity (búsqueda inversa) mediante gRPC.
    /// Busca CompaniaNegocio con IdAffinity y rol SPONSOR, retorna el LogoUrl desde la tabla Companias.
    /// </summary>
    /// <param name="idAffinity">IdAffinity de CompaniaNegocio (ID_SPONSOR numérico)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (Encontrado, NombreCompania, LogoUrl). NombreCompania y LogoUrl provienen de la tabla Companias. LogoUrl es la URL del blob para obtener la imagen del logo.</returns>
    Task<(bool Encontrado, string? NombreCompania, string? LogoUrl)> ObtenerLogoUrlPorIdAffinityAsync(
        int idAffinity,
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
