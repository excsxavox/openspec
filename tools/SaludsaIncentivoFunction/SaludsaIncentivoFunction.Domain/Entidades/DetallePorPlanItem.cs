namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Una fila del detalle por plan dentro del resultado agrupado por persona.
/// </summary>
public class DetallePorPlanItem
{
    /// <summary>Identificador del plan (producto).</summary>
    public int IdPlan { get; init; }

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
}
