namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para operaciones de estado de venta
/// </summary>
public interface IServicioVenta
{
    /// <summary>
    /// Obtiene el estado actual de una venta
    /// </summary>
    Task<VentaEstadoActual?> ObtenerEstadoActualAsync(
        Guid ventaId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Actualiza el estado de una venta y opcionalmente la columna IdCatTipoVenta (GUID del catálogo tipo venta).
    /// </summary>
    Task<bool> ActualizarEstadoAsync(
        Guid ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        long? idContratoAffinity = null,
        string? idCatTipoVenta = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO con el estado actual de una venta
/// </summary>
public class VentaEstadoActual
{
    public Guid VentaId { get; set; }
    public string EstadoActual { get; set; } = default!;
    public DateTime? FechaCambio { get; set; }
    public string? EstadoAnterior { get; set; }
}
