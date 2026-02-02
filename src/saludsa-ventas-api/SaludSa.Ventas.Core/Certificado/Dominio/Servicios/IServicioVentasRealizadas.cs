using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para operaciones de ventas realizadas
/// </summary>
public interface IServicioVentasRealizadas
{
    /// <summary>
    /// Obtiene las ventas realizadas de un usuario
    /// </summary>
    Task<IEnumerable<VentaRealizada>> ObtenerAsync(
        int usuarioId,
        CancellationToken cancellationToken);
}

/// <summary>
/// DTO que representa una venta realizada
/// </summary>
public sealed class VentaRealizada
{
    public Guid VentaId { get; init; }
    public int UsuarioId { get; init; }

    public string Estado { get; init; } = string.Empty;
    public DateTime FechaCreacion { get; init; }
    public DateTime FechaRealizacion { get; init; }

    public string Producto { get; init; } = string.Empty;
    public string Canal { get; init; } = string.Empty;

    public string NumeroOperacion { get; init; } = string.Empty;

    public decimal Monto { get; init; }
}