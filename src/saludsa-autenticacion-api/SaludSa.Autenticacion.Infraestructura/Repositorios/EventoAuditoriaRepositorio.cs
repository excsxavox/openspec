using Microsoft.EntityFrameworkCore;
using SaludSa.Autenticacion.Infraestructura.Persistencia;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Repositorios;

namespace SaludSa.Autenticacion.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio para eventos de auditoría usando EF Core.
/// </summary>
public class EventoAuditoriaRepositorio : IEventoAuditoriaRepositorio
{
    private readonly AutenticacionContextoDb _contexto;

    public EventoAuditoriaRepositorio(AutenticacionContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<EventoAuditoria> CrearAsync(EventoAuditoria evento)
    {
        _contexto.EventosAuditoria.Add(evento);
        await _contexto.SaveChangesAsync();
        return evento;
    }

    public async Task<List<EventoAuditoria>> ObtenerPorUsuarioAsync(Guid idUsuario, int limite = 100)
    {
        return await _contexto.EventosAuditoria
            .Where(e => e.IdUsuario == idUsuario)
            .OrderByDescending(e => e.Timestamp)
            .Take(limite)
            .ToListAsync();
    }

    public async Task<List<EventoAuditoria>> ObtenerPorTipoAsync(string tipoEvento, int limite = 100)
    {
        return await _contexto.EventosAuditoria
            .Where(e => e.TipoEvento == tipoEvento)
            .OrderByDescending(e => e.Timestamp)
            .Take(limite)
            .ToListAsync();
    }

    public async Task<List<EventoAuditoria>> ObtenerPorRangoFechasAsync(DateTime fechaInicio, DateTime fechaFin, int limite = 1000)
    {
        return await _contexto.EventosAuditoria
            .Where(e => e.Timestamp >= fechaInicio && e.Timestamp <= fechaFin)
            .OrderByDescending(e => e.Timestamp)
            .Take(limite)
            .ToListAsync();
    }

    public async Task EliminarAntiguosAsync(int diasAntiguedad)
    {
        var fechaLimite = DateTime.UtcNow.AddDays(-diasAntiguedad);

        var antiguos = await _contexto.EventosAuditoria
            .Where(e => e.Timestamp < fechaLimite)
            .ToListAsync();

        _contexto.EventosAuditoria.RemoveRange(antiguos);
        await _contexto.SaveChangesAsync();
    }
}
