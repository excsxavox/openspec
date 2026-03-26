using Microsoft.EntityFrameworkCore;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Infraestructura.Persistencia;

namespace SaludSa.Autenticacion.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Sesión
/// </summary>
public class SesionRepositorio : ISesionRepositorio
{
    private readonly AutenticacionContextoDb _contexto;

    /// <summary>
    /// Constructor del repositorio
    /// </summary>
    /// <param name="contexto">Contexto de base de datos</param>
    public SesionRepositorio(AutenticacionContextoDb contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Crea una nueva sesión en la base de datos
    /// </summary>
    /// <param name="sesion">Sesión a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Sesión creada con ID asignado</returns>
    public async Task<Sesion> CrearSesionAsync(Sesion sesion, CancellationToken cancellationToken = default)
    {
        _contexto.Sesiones.Add(sesion);
        await _contexto.SaveChangesAsync(cancellationToken);
        return sesion;
    }

    /// <summary>
    /// Obtiene la sesión activa más reciente de un usuario
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Sesión activa más reciente o null si no existe</returns>
    public async Task<Sesion?> ObtenerSesionActivaPorUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        return await _contexto.Sesiones
            .Where(s => s.IdUsuario == idUsuario && s.EstaActiva)
            .OrderByDescending(s => s.FechaInicio)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene una sesión por su ID
    /// </summary>
    /// <param name="idSesion">ID de la sesión</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Sesión encontrada o null si no existe</returns>
    public async Task<Sesion?> ObtenerSesionPorIdAsync(Guid idSesion, CancellationToken cancellationToken = default)
    {
        return await _contexto.Sesiones
            .FirstOrDefaultAsync(s => s.IdSesion == idSesion, cancellationToken);
    }

    public async Task ActualizarUltimaActividadAsync(Guid idSesion, CancellationToken cancellationToken = default)
    {
        var sesion = await _contexto.Sesiones.FindAsync(new object[] { idSesion }, cancellationToken);
        if (sesion != null)
        {
            sesion.FechaUltimaActividad = DateTime.UtcNow;
            await _contexto.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Finaliza una sesión marcándola como inactiva
    /// </summary>
    /// <param name="idSesion">ID de la sesión</param>
    /// <param name="motivo">Motivo de finalización (ej: "LOGOUT", "TIMEOUT")</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task FinalizarSesionAsync(Guid idSesion, string motivo, CancellationToken cancellationToken = default)
    {
        var sesion = await _contexto.Sesiones.FindAsync(new object[] { idSesion }, cancellationToken);
        if (sesion != null)
        {
            sesion.EstaActiva = false;
            sesion.MotivoFinalizacion = motivo;
            sesion.FechaFinalizacion = DateTime.UtcNow;
            await _contexto.SaveChangesAsync(cancellationToken);
        }
    }
}

