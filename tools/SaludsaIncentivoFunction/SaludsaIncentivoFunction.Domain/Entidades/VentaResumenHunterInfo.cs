namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Resultado del resumen de ventas Hunter: por vendedor, cantidades por tipo de plan (Titular Solo / Titular+Familia) y total.
/// </summary>
public class VentaResumenHunterInfo
{
    /// <summary>Identificador del vendedor (ejecutivo).</summary>
    public Guid IdVendedor { get; init; }

    /// <summary>Cantidad de ventas Plan Titular Solo en el período.</summary>
    public int VentasTitularSolo { get; init; }

    /// <summary>Cantidad de ventas Plan Titular+Familia en el período.</summary>
    public int VentasTitularFamilia { get; init; }

    /// <summary>Total de ventas (VentasTitularSolo + VentasTitularFamilia).</summary>
    public int TotalVentas { get; init; }
}
