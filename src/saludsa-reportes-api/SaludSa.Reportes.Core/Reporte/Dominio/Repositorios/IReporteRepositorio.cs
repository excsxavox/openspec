using Reportes.Dominio.Entidades;

namespace Reportes.Dominio.Repositorios;

public interface IReporteRepositorio
{
    Task<Reporte?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Reporte>> ObtenerTodosAsync(CancellationToken cancellationToken = default);
    Task AgregarAsync(Reporte reporte, CancellationToken cancellationToken = default);
    Task ActualizarAsync(Reporte reporte, CancellationToken cancellationToken = default);
    Task EliminarAsync(Guid id, CancellationToken cancellationToken = default);
}
