using Microsoft.EntityFrameworkCore;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Infraestructura.Persistencia;

namespace SaludSa.Autenticacion.Infraestructura.Repositorios;

public class SesionRepositorio : ISesionRepositorio
{
    private readonly AutenticacionContextoDb _contexto;

    public SesionRepositorio(AutenticacionContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<Sesion> CrearSesionAsync(Sesion sesion, CancellationToken cancellationToken = default)
    {
        _contexto.Sesiones.Add(sesion);
        await _contexto.SaveChangesAsync(cancellationToken);
        return sesion;
    }

    public async Task<Sesion?> ObtenerSesionActivaPorUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        return await _contexto.Sesiones
            .Where(s => s.IdUsuario == idUsuario && s.EstaActiva)
            .OrderByDescending(s => s.FechaInicio)
            .FirstOrDefaultAsync(cancellationToken);
    }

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

