namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Una fila del detalle por plan dentro del resultado agrupado por persona.
/// </summary>
public class DetallePorPlanItem
{
    /// <summary>Identificador del plan en venta (<c>Venta.IdPlan</c>).</summary>
    public int IdPlan { get; init; }

    /// <summary>Grupo de producto en venta (<c>Venta.IdGrupoProducto</c>).</summary>
    public int IdGrupoProducto { get; init; }

    /// <summary>Producto en venta (<c>Venta.IdProducto</c>); <c>null</c> si la fila es agregación por grupo.</summary>
    public int? IdProducto { get; init; }

    /// <summary>Nombre según parámetros API de catálogo o exclusión Internacional.</summary>
    public string? NombreProductoParametrizado { get; init; }

    /// <summary><c>true</c> si es fila sintética por agregación de catálogo (<see cref="IdPlan"/> <c>0</c>).</summary>
    public bool EsAgregacionPorGrupoProducto { get; init; }

    /// <summary>Ventas del mes actual cobradas.</summary>
    public int VentasMesActualCobradas { get; init; }

    /// <summary>Ventas de meses anteriores cobradas en el período.</summary>
    public int VentasMesesAnterioresCobradas { get; init; }

    /// <summary>Ventas cobradas y digitalizadas.</summary>
    public int VentasCobradasDigitalizadas { get; init; }

    /// <summary>Upgrades del mes actual cobrados en el período.</summary>
    public int UpgradesMesActualCobradas { get; init; }

    /// <summary>Upgrades de meses anteriores cobrados en el período.</summary>
    public int UpgradesMesesAnterioresCobradas { get; init; }

    /// <summary>Upgrades cobrados y digitalizados.</summary>
    public int UpgradesCobradasDigitalizadas { get; init; }

    /// <summary>Puntos ganados por ventas.</summary>
    public int PuntosGanadosVentas { get; init; }

    /// <summary>Puntos ganados por upgrades.</summary>
    public int PuntosGanadosUpgrades { get; init; }

    /// <summary>Puntos ganados del plan (ventas + upgrades).</summary>
    public int PuntosGanadosPlan { get; init; }

    /// <summary>Puntos por ventas cobradas y digitalizadas en este plan.</summary>
    public int TotalPuntosDigitalizadosPlan { get; init; }

    /// <summary>Indica si el plan/producto admite upgrades según parametrización.</summary>
    public bool HasUpgrade { get; init; }
}
