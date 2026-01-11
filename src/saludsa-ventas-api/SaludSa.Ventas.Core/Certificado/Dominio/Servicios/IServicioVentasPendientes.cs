using System;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

public interface IServicioVentasPendientes
{
    Task<IReadOnlyCollection<VentaPendiente>> ObtenerPendientesAsync(
        int usuarioId,
        CancellationToken cancellationToken);

    Task<bool> ReabrirAsync(
        Guid ventaId,
        int usuarioId,
        CancellationToken cancellationToken);

    Task<bool> ContinuarAsync(
        Guid ventaId,
        int usuarioId,
        CancellationToken cancellationToken);
}

public class VentaPendiente
{
    public Guid VentaId { get; init; }
    public int UsuarioId { get; init; }

    public string Estado { get; init; } = string.Empty;
    public decimal Monto { get; init; }
    public DateTime FechaCreacion { get; init; }

    public string Producto { get; init; } = string.Empty;
    public string Canal { get; init; } = string.Empty;
}