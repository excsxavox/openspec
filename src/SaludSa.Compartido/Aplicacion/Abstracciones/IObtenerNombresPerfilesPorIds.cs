namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Puerto para obtener los nombres de varios perfiles por identificador en una sola llamada (gRPC Perfil).
/// </summary>
public interface IObtenerNombresPerfilesPorIds
{
    /// <summary>
    /// Obtiene el nombre de cada perfil solicitado. Los identificadores inexistentes o no disponibles devuelven valor null en el mapa.
    /// </summary>
    /// <param name="idsPerfil">Identificadores de perfil (se ignoran <see cref="Guid.Empty"/>).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Mapa id de perfil → nombre (null si no se pudo resolver).</returns>
    Task<IReadOnlyDictionary<Guid, string?>> ObtenerNombresPerfilesAsync(
        IReadOnlyCollection<Guid> idsPerfil,
        CancellationToken cancellationToken = default);
}
