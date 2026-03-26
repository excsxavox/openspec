namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Puerto para obtener el nombre de un perfil por su identificador (vía gRPC Perfil).
/// </summary>
public interface IObtenerNombrePerfilPorId
{
    /// <summary>
    /// Obtiene el nombre del perfil correspondiente al ID indicado.
    /// </summary>
    /// <param name="idPerfil">ID del perfil</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Nombre del perfil o null si no existe, no está disponible o hay error</returns>
    Task<string?> ObtenerNombrePerfilAsync(Guid idPerfil, CancellationToken cancellationToken = default);
}
