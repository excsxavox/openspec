namespace SaludSa.Digitalizacion.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para consultar información del usuario desde el servicio de usuarios
/// </summary>
public interface IServicioUsuarioExterno
{
    /// <summary>
    /// Obtiene el ID del Sponsor del usuario
    /// </summary>
    Task<Guid?> ObtenerIdSponsorAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el ID de la agencia del usuario
    /// </summary>
    Task<Guid?> ObtenerIdAgenciaAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el nombre del perfil del usuario
    /// </summary>
    Task<string?> ObtenerNombrePerfilAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default);
}
