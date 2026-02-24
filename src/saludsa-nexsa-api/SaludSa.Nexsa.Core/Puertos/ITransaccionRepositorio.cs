using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Dominio.Entidades;

namespace SaludSa.Nexsa.Core.Puertos;

/// <summary>
/// Puerto de salida para acceso a datos de transacciones.
/// </summary>
public interface ITransaccionRepositorio
{
    /// <summary>
    /// Consulta transacciones con filtros y paginación.
    /// </summary>
    Task<(List<Transaccion> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarTransaccionesRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta transacciones con filtros sin paginación.
    /// </summary>
    Task<List<Transaccion>> ConsultarSinPaginacionAsync(
        ConsultarTransaccionesRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una transacción por su identificador.
    /// </summary>
    Task<Transaccion?> ObtenerPorIdAsync(Guid idTransaccion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una nueva transacción.
    /// </summary>
    Task<Transaccion> CrearAsync(Transaccion transaccion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una transacción existente.
    /// </summary>
    Task<Transaccion> ActualizarAsync(Transaccion transaccion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina lógicamente (soft delete) una transacción.
    /// </summary>
    Task EliminarAsync(Transaccion transaccion, CancellationToken cancellationToken = default);
}
