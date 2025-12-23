using Microsoft.EntityFrameworkCore;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Infraestructura.Persistencia;

namespace SaludSa.Autenticacion.Infraestructura.Repositorios;

public class RefreshTokenRepositorio : IRefreshTokenRepositorio
{
    private readonly AutenticacionContextoDb _contexto;

    public RefreshTokenRepositorio(AutenticacionContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<RefreshToken> GuardarRefreshTokenAsync(RefreshToken token, CancellationToken cancellationToken = default)
    {
        _contexto.RefreshTokens.Add(token);
        await _contexto.SaveChangesAsync(cancellationToken);
        return token;
    }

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
}

