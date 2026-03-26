using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de ventas pendientes
/// </summary>
public interface IVentasPendientesRepositorio
{
    /// <summary>
    /// Obtiene las ventas pendientes de un usuario
    /// </summary>
    Task<IReadOnlyCollection<VentaPendiente>> ObtenerPendientesAsync(
        int usuarioId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Reabre una venta pendiente para que el usuario pueda continuar editándola
    /// </summary>
    Task<bool> ReabrirAsync(
        Guid ventaId,
        int usuarioId,
        CancellationToken cancellationToken);
}
