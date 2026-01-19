using Microsoft.Extensions.Logging;
using SaludSa.Digitalizacion.Core.Dominio.Entidades;
using SaludSa.Digitalizacion.Core.Puertos.Salida;
using SaludSa.Digitalizacion.Infraestructura.Persistencia;

namespace SaludSa.Digitalizacion.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de logs de auditoría
/// </summary>
public class LogAuditoriaRepositorio : ILogAuditoriaRepositorio
{
    private readonly DigitalizacionContextoDb _contexto;
    private readonly ILogger<LogAuditoriaRepositorio> _logger;

    public LogAuditoriaRepositorio(
        DigitalizacionContextoDb contexto,
        ILogger<LogAuditoriaRepositorio> logger)
    {
        _contexto = contexto;
        _logger = logger;
    }

    public async Task CrearAsync(
        LogAuditoriaDigitalizacion log,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _contexto.LogsAuditoria.Add(log);
            await _contexto.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear log de auditoría");
            throw;
        }
    }
}
