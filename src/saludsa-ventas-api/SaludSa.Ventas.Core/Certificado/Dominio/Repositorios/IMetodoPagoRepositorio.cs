using SaludSa.Ventas.Core.Certificado.Entidades;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

public interface IMetodoPagoRepositorio
{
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
