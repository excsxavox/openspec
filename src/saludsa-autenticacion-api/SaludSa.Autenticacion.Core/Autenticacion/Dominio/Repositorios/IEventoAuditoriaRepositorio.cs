using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestionar eventos de auditoría de autenticación.
/// </summary>
public interface IEventoAuditoriaRepositorio
{
    /// <summary>
    /// Registra un evento de auditoría.
    /// </summary>
    Task<EventoAuditoria> CrearAsync(EventoAuditoria evento);

    /// <summary>
    /// Obtiene eventos de auditoría por usuario.
    /// </summary>
    Task<List<EventoAuditoria>> ObtenerPorUsuarioAsync(Guid idUsuario, int limite = 100);

    /// <summary>
    /// Obtiene eventos de auditoría por tipo.
    /// </summary>
    Task<List<EventoAuditoria>> ObtenerPorTipoAsync(string tipoEvento, int limite = 100);

    /// <summary>
    /// Obtiene eventos de auditoría en un rango de fechas.
    /// </summary>
    Task<List<EventoAuditoria>> ObtenerPorRangoFechasAsync(DateTime fechaInicio, DateTime fechaFin, int limite = 1000);

    /// <summary>
    /// Elimina eventos de auditoría antiguos (limpieza).
    /// </summary>
    Task EliminarAntiguosAsync(int diasAntiguedad);
}
