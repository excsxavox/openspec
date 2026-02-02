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

    /// <summary>
    /// Constructor del repositorio
    /// </summary>
    /// <param name="contexto">Contexto de base de datos</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public RepositorioUsuarioPerfil(
        PerfilContextoDb contexto,
        ILogger<RepositorioUsuarioPerfil> logger)
    {
        _contexto = contexto;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene el perfil activo y vigente de un usuario con sus componentes asignados
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil activo del usuario o null si no tiene uno asignado</returns>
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

    /// <summary>
    /// Obtiene todos los perfiles asignados a un usuario
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de perfiles asignados al usuario</returns>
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

    /// <summary>
    /// Crea una nueva asignación de perfil a usuario
    /// </summary>
    /// <param name="usuarioPerfil">Asignación de perfil a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Asignación de perfil creada</returns>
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

    /// <summary>
    /// Actualiza el perfil asignado a un usuario (desactiva el anterior y crea uno nuevo)
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="idPerfil">ID del nuevo perfil a asignar</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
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

    /// <summary>
    /// Asigna un perfil a un usuario (desactiva perfiles anteriores si existen y crea uno nuevo)
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="idPerfil">ID del perfil a asignar</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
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

