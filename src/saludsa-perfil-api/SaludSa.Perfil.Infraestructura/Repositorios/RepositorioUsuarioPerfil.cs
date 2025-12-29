using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Core.Puertos;
using SaludSa.Perfil.Infraestructura.Persistencia;

namespace SaludSa.Perfil.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de PerfilUsuario
/// </summary>
public class RepositorioUsuarioPerfil : IRepositorioUsuarioPerfil
{
    private readonly PerfilContextoDb _contexto;
    private readonly ILogger<RepositorioUsuarioPerfil> _logger;

    public RepositorioUsuarioPerfil(
        PerfilContextoDb contexto,
        ILogger<RepositorioUsuarioPerfil> logger)
    {
        _contexto = contexto;
        _logger = logger;
    }

    public async Task<PerfilUsuario?> ObtenerPerfilActivoPorUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Buscando perfil activo para usuario: {IdUsuario}", idUsuario);

        var ahora = DateTime.UtcNow;

        var usuarioPerfil = await _contexto.UsuarioPerfiles
            .Include(up => up.Perfil)
                .ThenInclude(p => p.PerfilComponentesUI.Where(pc => pc.Activo))
            .Where(up => up.IdUsuario == idUsuario
                && up.Activo
                && up.VigenteDesde <= ahora
                && (!up.VigenteHasta.HasValue || up.VigenteHasta.Value >= ahora))
            .OrderByDescending(up => up.FechaAsignacion)
            .FirstOrDefaultAsync(cancellationToken);

        if (usuarioPerfil != null)
        {
            _logger.LogInformation(
                "Perfil activo encontrado: {CodigoPerfil}",
                usuarioPerfil.Perfil.CodigoPerfil);
        }
        else
        {
            _logger.LogWarning("No se encontró perfil activo para usuario: {IdUsuario}", idUsuario);
        }

        return usuarioPerfil;
    }

    public async Task<List<PerfilUsuario>> ObtenerPerfilesPorUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.UsuarioPerfiles
            .Include(up => up.Perfil)
            .Where(up => up.IdUsuario == idUsuario && up.Activo)
            .OrderByDescending(up => up.FechaAsignacion)
            .ToListAsync(cancellationToken);
    }

    public async Task<PerfilUsuario> CrearAsync(
        PerfilUsuario usuarioPerfil,
        CancellationToken cancellationToken = default)
    {
        await _contexto.UsuarioPerfiles.AddAsync(usuarioPerfil, cancellationToken);
        await _contexto.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Perfil asignado al usuario {IdUsuario}: {IdPerfil}",
            usuarioPerfil.IdUsuario,
            usuarioPerfil.IdPerfil);

        return usuarioPerfil;
    }
}

