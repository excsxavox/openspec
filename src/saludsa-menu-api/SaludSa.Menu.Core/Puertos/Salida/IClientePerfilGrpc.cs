namespace SaludSa.Menu.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para consultar Perfil API vía gRPC
/// </summary>
public interface IClientePerfilGrpc
{
    /// <summary>
    /// Obtiene los IDs de ComponentesUI asignados al perfil activo de un usuario
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de IDs de ComponentesUI del usuario</returns>
    Task<IEnumerable<Guid>> ObtenerComponentesUIUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default);
}
