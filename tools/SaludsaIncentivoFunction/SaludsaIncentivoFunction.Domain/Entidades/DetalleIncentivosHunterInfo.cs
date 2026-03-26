namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Resultado del detalle de incentivos Hunter: por vendedor o por gerente.
/// Cuando codigoPerfil = COMISIONA: una fila por vendedor (IdVendedor, ConPresupuesto).
/// Cuando codigoPerfil = GERENTE: una fila por gerente (IdGerente, NumeroVendedores).
/// En ambos casos incluye ventas por tipo de plan (Titular Solo / Titular+Familia) y total.
/// </summary>
public class DetalleIncentivosHunterInfo
{
    /// <summary>Identificador del vendedor (cuando codigoPerfil = COMISIONA).</summary>
    public Guid? IdVendedor { get; init; }

    /// <summary>Identificador del gerente (cuando codigoPerfil = GERENTE).</summary>
    public Guid? IdGerente { get; init; }

    /// <summary>Cantidad de ventas Plan Titular Solo en el período.</summary>
    public int VentasTitularSolo { get; init; }

    /// <summary>Cantidad de ventas Plan Titular+Familia en el período.</summary>
    public int VentasTitularFamilia { get; init; }

    /// <summary>Total de ventas (VentasTitularSolo + VentasTitularFamilia).</summary>
    public int TotalVentas { get; init; }

    /// <summary>Número de vendedores bajo el gerente (solo cuando codigoPerfil = GERENTE). Hunter: COMISIONA o VENDEDOR en <c>ZonificacionVenta</c> en el período.</summary>
    public int? NumeroVendedores { get; init; }

    /// <summary>Indica si el vendedor tiene presupuesto (solo vista por vendedor). VENDEDOR en <c>ZonificacionVenta</c> en el período → sin presupuesto (false); COMISIONA → true; si no aplica, null.</summary>
    public bool? ConPresupuesto { get; init; }
}
