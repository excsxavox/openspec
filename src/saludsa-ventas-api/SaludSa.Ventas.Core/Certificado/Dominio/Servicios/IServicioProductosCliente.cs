using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para obtener productos (planes/pólizas) de un cliente
/// </summary>
public interface IServicioProductosCliente
{
    /// <summary>
    /// Obtiene los productos (ventas) de un cliente
    /// </summary>
    Task<IEnumerable<ProductoClienteDominio>> ObtenerProductosAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        bool soloActivos,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Entidad de dominio que representa un producto del cliente
/// </summary>
public sealed class ProductoClienteDominio
{
    public Guid IdVenta { get; init; }
    public int IdPlan { get; init; }
    public Guid IdCompania { get; init; }
    public decimal Monto { get; init; }
    public string IdCatPeriodicidadPago { get; init; } = string.Empty;
    public string IdCatEstado { get; init; } = string.Empty;
    public bool Activo { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime? FechaVenta { get; init; }
    public Guid IdClienteTipoContratante { get; init; }
    public Guid IdClienteTipoTitular { get; init; }
    public Guid? IdClienteConsulta { get; init; } // ID del cliente que se está consultando
    public string? NumeroCertificado { get; init; }
}
