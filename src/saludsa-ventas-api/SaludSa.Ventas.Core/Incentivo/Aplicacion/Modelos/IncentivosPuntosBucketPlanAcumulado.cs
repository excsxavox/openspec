using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

/// <summary>
/// Acumulador mutable por <c>IdPlan</c> para armar <see cref="IncentivosPuntosDetallePlanDto"/> en listados por vendedor.
/// </summary>
public sealed class IncentivosPuntosBucketPlanAcumulado
{
    /// <summary>
    /// Inicializa el bucket con identificadores de plan, grupo y producto de la primera venta que lo crea.
    /// </summary>
    public IncentivosPuntosBucketPlanAcumulado(int idPlan, int idGrupoProducto, int idProducto)
    {
        IdPlan = idPlan;
        IdGrupoProducto = idGrupoProducto;
        IdProducto = idProducto;
    }

    /// <summary>Identificador de plan.</summary>
    public int IdPlan { get; }

    /// <summary>Grupo de producto.</summary>
    public int IdGrupoProducto { get; }

    /// <summary>Producto.</summary>
    public int IdProducto { get; }

    /// <summary>Nombre comercial resuelto (parametrización o catálogo).</summary>
    public string? NombreProductoParametrizado { get; set; }

    /// <summary>Conteo de ventas nuevas cobradas.</summary>
    public int VentasNuevasCobradas { get; set; }

    /// <summary>Upgrades cobrados imputados al mes de la venta.</summary>
    public int UpgradesMesActualCobradas { get; set; }

    /// <summary>Upgrades de ventas anteriores cobrados en el período.</summary>
    public int UpgradesMesesAnterioresCobradas { get; set; }

    /// <summary>Upgrades cobrados y digitalizados.</summary>
    public int UpgradesCobradasDigitalizadas { get; set; }

    /// <summary>Puntos por ventas nuevas.</summary>
    public decimal PuntosGanadosVentas { get; set; }

    /// <summary>Puntos por upgrades.</summary>
    public decimal PuntosGanadosUpgrades { get; set; }

    /// <summary>Suma de puntos digitalizados del plan.</summary>
    public decimal TotalPuntosDigitalizadosPlan { get; set; }

    /// <summary>
    /// Construye el DTO de salida para el detalle por plan.
    /// </summary>
    public IncentivosPuntosDetallePlanDto ToDto() =>
        new()
        {
            IdPlan = IdPlan,
            IdGrupoProducto = IdGrupoProducto,
            IdProducto = IdProducto,
            EsAgregacionPorGrupoProducto = false,
            NombreProductoParametrizado = NombreProductoParametrizado,
            VentasNuevasCobradas = VentasNuevasCobradas,
            UpgradesMesActualCobradas = UpgradesMesActualCobradas,
            UpgradesMesesAnterioresCobradas = UpgradesMesesAnterioresCobradas,
            UpgradesCobradasDigitalizadas = UpgradesCobradasDigitalizadas,
            PuntosGanadosVentas = PuntosGanadosVentas,
            PuntosGanadosUpgrades = PuntosGanadosUpgrades,
            PuntosGanadosPlan = PuntosGanadosVentas + PuntosGanadosUpgrades,
            TotalPuntosDigitalizadosPlan = TotalPuntosDigitalizadosPlan
        };
}
