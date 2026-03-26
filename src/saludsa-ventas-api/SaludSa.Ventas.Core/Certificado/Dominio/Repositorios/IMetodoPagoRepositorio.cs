using SaludSa.Ventas.Core.Certificado.Entidades;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de Método de Pago
/// </summary>
public interface IMetodoPagoRepositorio
{
    /// <summary>
    /// Obtiene los métodos de pago asociados a una venta
    /// </summary>
    Task<IEnumerable<MetodoPago>> ObtenerPorVentaAsync(
        Guid idVentas,
        CancellationToken cancellationToken);

    /// <summary>
    /// Obtiene un método de pago por su ID (sin tracking, para consultas)
    /// </summary>
    Task<MetodoPago?> ObtenerPorIdAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un método de pago por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<MetodoPago?> ObtenerPorIdConTrackingAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega un nuevo método de pago
    /// </summary>
    Task<MetodoPago> AgregarAsync(
        MetodoPago metodoPago,
        CancellationToken cancellationToken);

    /// <summary>
    /// Actualiza un método de pago existente
    /// </summary>
    Task<MetodoPago> ActualizarAsync(
        MetodoPago metodoPago,
        CancellationToken cancellationToken = default);
}
