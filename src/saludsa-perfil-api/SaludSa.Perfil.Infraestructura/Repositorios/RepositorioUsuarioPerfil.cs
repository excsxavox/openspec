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
    private const string UsuarioSistema = "sistema";
    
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
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Buscando perfil activo para usuario: {IdUsuario}", idUsuario);
        }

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
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var codigoPerfil = usuarioPerfil.Perfil.CodigoPerfil;
                _logger.LogInformation(
                    "Perfil activo encontrado: {CodigoPerfil}",
                    codigoPerfil);
            }
        }
        else
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("No se encontró perfil activo para usuario: {IdUsuario}", idUsuario);
            }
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

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var idUsuario = usuarioPerfil.IdUsuario;
            var idPerfil = usuarioPerfil.IdPerfil;
            _logger.LogInformation(
                "Perfil asignado al usuario {IdUsuario}: {IdPerfil}",
                idUsuario,
                idPerfil);
        }

        return usuarioPerfil;
    }

    public async Task ActualizarPerfilUsuarioAsync(
        Guid idUsuario,
        Guid idPerfil,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Actualizando perfil del usuario {IdUsuario} a {IdPerfil}", idUsuario, idPerfil);
        }

        // Desactivar todos los perfiles activos del usuario
        var perfilesActivos = await _contexto.UsuarioPerfiles
            .Where(up => up.IdUsuario == idUsuario && up.Activo)
            .ToListAsync(cancellationToken);

        foreach (var perfilUsuario in perfilesActivos)
        {
            perfilUsuario.Eliminar(UsuarioSistema);
            _contexto.UsuarioPerfiles.Update(perfilUsuario);
        }

        // Crear nueva asignación de perfil
        var ahora = DateTime.UtcNow;
        var nuevoPerfilUsuario = new PerfilUsuario(
            idUsuario: idUsuario,
            idPerfil: idPerfil,
            idCompania: idCompania,
            vigenteDesde: ahora,
            vigenteHasta: null, // Sin fecha de vencimiento
            usuarioAuditoria: UsuarioSistema
        );

        await _contexto.UsuarioPerfiles.AddAsync(nuevoPerfilUsuario, cancellationToken);
        await _contexto.SaveChangesAsync(cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Perfil actualizado para usuario {IdUsuario}: nuevo perfil {IdPerfil}",
                idUsuario,
                idPerfil);
        }
    }

    public async Task AsignarPerfilAUsuarioAsync(
        Guid idUsuario,
        Guid idPerfil,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Asignando perfil {IdPerfil} al usuario {IdUsuario}", idPerfil, idUsuario);
        }

        // Desactivar todos los perfiles activos del usuario (si existen)
        var perfilesActivos = await _contexto.UsuarioPerfiles
            .Where(up => up.IdUsuario == idUsuario && up.Activo)
            .ToListAsync(cancellationToken);

        foreach (var perfilUsuario in perfilesActivos)
        {
            perfilUsuario.Eliminar(UsuarioSistema);
            _contexto.UsuarioPerfiles.Update(perfilUsuario);
        }

        // Crear nueva asignación de perfil
        var ahora = DateTime.UtcNow;
        var nuevoPerfilUsuario = new PerfilUsuario(
            idUsuario: idUsuario,
            idPerfil: idPerfil,
            idCompania: idCompania,
            vigenteDesde: ahora,
            vigenteHasta: null, // Sin fecha de vencimiento
            usuarioAuditoria: UsuarioSistema
        );

        await _contexto.UsuarioPerfiles.AddAsync(nuevoPerfilUsuario, cancellationToken);
        await _contexto.SaveChangesAsync(cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Perfil {IdPerfil} asignado exitosamente al usuario {IdUsuario}",
                idPerfil,
                idUsuario);
        }
    }
}

