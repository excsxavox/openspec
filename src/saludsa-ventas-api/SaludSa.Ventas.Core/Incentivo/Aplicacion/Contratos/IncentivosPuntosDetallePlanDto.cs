namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Detalle de puntos por plan (o agregación por grupo de producto) en incentivos por puntos.
/// </summary>
public class IncentivosPuntosDetallePlanDto
{
    /// <summary>Identificador de plan en venta; 0 si la fila es agregación por grupo.</summary>
    public int IdPlan { get; set; }

    /// <summary>Grupo de producto en venta, si aplica.</summary>
    public int? IdGrupoProducto { get; set; }

    /// <summary>Producto en venta; null en filas solo de grupo.</summary>
    public int? IdProducto { get; set; }

    /// <summary>Indica si la fila agrupa varios planes bajo un grupo de producto.</summary>
    public bool EsAgregacionPorGrupoProducto { get; set; }

    /// <summary>
    /// Identificador de la fila <c>IncentivoParametros</c> con <c>Tipo=AGRUPACION</c> cuando el detalle proviene del catálogo de agrupación.
    /// </summary>
    public Guid? IdParametroAgrupacion { get; set; }

    /// <summary>Nombre comercial desde parametrización.</summary>
    public string? NombreProductoParametrizado { get; set; }

    /// <summary>Ventas nuevas cobradas en el período.</summary>
    public int VentasNuevasCobradas { get; set; }

    /// <summary>Upgrades del mes actual cobrados.</summary>
    public int UpgradesMesActualCobradas { get; set; }

    /// <summary>Upgrades de meses anteriores cobrados en el período.</summary>
    public int UpgradesMesesAnterioresCobradas { get; set; }

    /// <summary>Upgrades cobrados y digitalizados.</summary>
    public int UpgradesCobradasDigitalizadas { get; set; }

    /// <summary>
    /// Total de ventas cobradas en el período imputadas a meses anteriores: ventas nuevas de cartera más <see cref="UpgradesMesesAnterioresCobradas"/>.
    /// </summary>
    public int VentasCobradasMesesAnteriores { get; set; }

    /// <summary>
    /// Total de ventas cobradas en el período y digitalizadas: nuevas digitalizadas más <see cref="UpgradesCobradasDigitalizadas"/>.
    /// </summary>
    public int VentasCobradasDigitalizadas { get; set; }

    /// <summary>Puntos por ventas nuevas.</summary>
    public decimal PuntosGanadosVentas { get; set; }

    /// <summary>Puntos por upgrades.</summary>
    public decimal PuntosGanadosUpgrades { get; set; }

    /// <summary>Total de puntos ganados en el plan o grupo.</summary>
    public decimal PuntosGanadosPlan { get; set; }

    /// <summary>Total de puntos digitalizados imputados al plan.</summary>
    public decimal TotalPuntosDigitalizadosPlan { get; set; }
}
