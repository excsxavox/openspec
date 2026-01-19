using SaludSa.Digitalizacion.Core.Dominio.Entidades;

namespace SaludSa.Digitalizacion.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para operaciones de repositorio de logs de auditoría
/// </summary>
public interface ILogAuditoriaRepositorio
{
    /// <summary>
    /// Crea un nuevo log de auditoría
    /// </summary>
    Task CrearAsync(
        LogAuditoriaDigitalizacion log,
        CancellationToken cancellationToken = default);
}
