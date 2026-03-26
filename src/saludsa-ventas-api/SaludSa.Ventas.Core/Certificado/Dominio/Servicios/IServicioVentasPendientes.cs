using System;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para operaciones de ventas pendientes
/// </summary>
public interface IServicioVentasPendientes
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

    /// <summary>
    /// Continúa con una venta pendiente
    /// </summary>
    Task<bool> ContinuarAsync(
        Guid ventaId,
        int usuarioId,
        CancellationToken cancellationToken);
}

/// <summary>
/// DTO que representa una venta pendiente
/// </summary>
public class VentaPendiente
{
    public Guid VentaId { get; init; }
    public int UsuarioId { get; init; }

    public string Estado { get; init; } = string.Empty;
    public decimal Monto { get; init; }
    public DateTime? FechaCreacion { get; init; }

    public string Producto { get; init; } = string.Empty;
    public string Canal { get; init; } = string.Empty;
}