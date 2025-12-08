using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Servicios;

/// <summary>
/// Servicio para gestionar estado OAuth en Redis
/// </summary>
public interface IServicioEstadoOAuth
{
    /// <summary>
    /// Guarda una sesión OAuth en Redis
    /// </summary>
    Task GuardarSesionAsync(SesionOAuth sesion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una sesión OAuth desde Redis por su state
    /// </summary>
    Task<SesionOAuth?> ObtenerSesionAsync(string state, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina una sesión OAuth de Redis
    /// </summary>
    Task EliminarSesionAsync(string state, CancellationToken cancellationToken = default);

    /// <summary>
    /// Genera un nuevo state y nonce seguros
    /// </summary>
    (string State, string Nonce) GenerarStateYNonce();

    /// <summary>
    /// Obtiene una sesión OAuth y la elimina de Redis (operación atómica)
    /// </summary>
    Task<SesionOAuth?> ObtenerYEliminarEstadoAsync(string state, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda un refresh token en Redis asociado a un usuario
    /// </summary>
    Task GuardarRefreshTokenAsync(string refreshToken, Guid idUsuario, TimeSpan expiracion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el ID de usuario asociado a un refresh token y elimina el token de Redis
    /// </summary>
    Task<Guid?> ObtenerYEliminarRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalida (elimina) un refresh token de Redis
    /// </summary>
    Task InvalidarRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
}
