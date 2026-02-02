using Microsoft.EntityFrameworkCore;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Infraestructura.Persistencia;

namespace SaludSa.Autenticacion.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de RefreshToken
/// </summary>
public class RefreshTokenRepositorio : IRefreshTokenRepositorio
{
    private readonly AutenticacionContextoDb _contexto;

    /// <summary>
    /// Constructor del repositorio
    /// </summary>
    /// <param name="contexto">Contexto de base de datos</param>
    public RefreshTokenRepositorio(AutenticacionContextoDb contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Guarda un nuevo refresh token en la base de datos
    /// </summary>
    /// <param name="token">Refresh token a guardar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Refresh token guardado con ID asignado</returns>
    public async Task<RefreshToken> GuardarRefreshTokenAsync(RefreshToken token, CancellationToken cancellationToken = default)
    {
        _contexto.RefreshTokens.Add(token);
        await _contexto.SaveChangesAsync(cancellationToken);
        return token;
    }

    /// <summary>
    /// Vincula un refresh token con una sesión
    /// </summary>
    /// <param name="idRefreshToken">ID del refresh token</param>
    /// <param name="idSesion">ID de la sesión</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task VincularConSesionAsync(Guid idRefreshToken, Guid idSesion, CancellationToken cancellationToken = default)
    {
        var token = await _contexto.RefreshTokens.FindAsync(new object[] { idRefreshToken }, cancellationToken);
        if (token != null)
        {
            token.IdSesion = idSesion;
            await _contexto.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<RefreshToken?> ObtenerPorTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        return await _contexto.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
    }

    /// <summary>
    /// Revoca un refresh token marcándolo como revocado
    /// </summary>
    /// <param name="idToken">ID del refresh token</param>
    /// <param name="motivo">Motivo de revocación (ej: "LOGOUT", "ROTATION")</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task RevocarTokenAsync(Guid idToken, string motivo, CancellationToken cancellationToken = default)
    {
        var token = await _contexto.RefreshTokens.FindAsync(new object[] { idToken }, cancellationToken);
        if (token != null)
        {
            token.EstaRevocado = true;
            token.FechaRevocacion = DateTime.UtcNow;
            token.MotivoRevocacion = motivo;
            await _contexto.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Obtiene un refresh token activo (no revocado) por su hash
    /// </summary>
    /// <param name="tokenHash">Hash SHA-256 del token</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Refresh token activo encontrado o null si no existe o está revocado</returns>
    public async Task<RefreshToken?> ObtenerTokenActivoPorHashAsync(
        string tokenHash, 
        CancellationToken cancellationToken = default)
    {
        return await _contexto.RefreshTokens
            .FirstOrDefaultAsync(
                t => t.TokenHash == tokenHash && !t.EstaRevocado,
                cancellationToken);
    }

    public async Task<List<RefreshToken>> ObtenerTokensPorSesionAsync(
        Guid idSesion, 
        CancellationToken cancellationToken = default)
    {
        return await _contexto.RefreshTokens
            .Where(t => t.IdSesion == idSesion && !t.EstaRevocado)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Revoca todos los refresh tokens activos de una sesión
    /// </summary>
    /// <param name="idSesion">ID de la sesión</param>
    /// <param name="motivo">Motivo de revocación (ej: "LOGOUT")</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task RevocarTokensDeSesionAsync(
        Guid idSesion, 
        string motivo, 
        CancellationToken cancellationToken = default)
    {
        var tokens = await _contexto.RefreshTokens
            .Where(t => t.IdSesion == idSesion && !t.EstaRevocado)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.EstaRevocado = true;
            token.FechaRevocacion = DateTime.UtcNow;
            token.MotivoRevocacion = motivo;
        }

        await _contexto.SaveChangesAsync(cancellationToken);
    }
}

