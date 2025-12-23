using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestión de refresh tokens
/// </summary>
public interface IRefreshTokenRepositorio
{
    /// <summary>
    /// Guarda un refresh token en la base de datos
    /// </summary>
    Task<RefreshToken> GuardarRefreshTokenAsync(RefreshToken token, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Vincula un refresh token existente con una sesión
    /// </summary>
    Task VincularConSesionAsync(Guid idRefreshToken, Guid idSesion, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene un refresh token por su hash
    /// </summary>
    Task<RefreshToken?> ObtenerPorTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Revoca un refresh token
    /// </summary>
    Task RevocarTokenAsync(Guid idToken, string motivo, CancellationToken cancellationToken = default);
}

