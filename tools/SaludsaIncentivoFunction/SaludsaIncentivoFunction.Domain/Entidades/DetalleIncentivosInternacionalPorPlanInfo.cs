namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Resultado del detalle de incentivos Internacional por (idVendedor o idGerente) y plan.
/// Una fila por plan con métricas de ventas cobradas y puntos para la pantalla y para sumar total a la regla.
/// </summary>
public class DetalleIncentivosInternacionalPorPlanInfo
{
    /// <summary>Identificador del vendedor o del gerente (cuando codigoPerfil = GERENTE).</summary>
    public Guid IdVendedor { get; init; }

    /// <summary>Identificador del plan (producto).</summary>
    public int IdPlan { get; init; }

    /// <summary>
    /// Identificador de grupo de producto en venta (tabla Ventas). En fila agregada por catálogo coincide con el grupo colapsado.
    /// </summary>
    public int IdGrupoProducto { get; init; }

    /// <summary>Identificador de producto en venta. <c>null</c> en fila agregada por grupo de catálogo.</summary>
    public int? IdProducto { get; init; }

    /// <summary>
    /// <c>true</c> si la fila es agregación por catálogo Internacional (<see cref="IdPlan"/> = <c>0</c>, <see cref="IdGrupoProducto"/> del grupo).
    /// </summary>
    public bool EsAgregacionPorGrupoProducto { get; init; }

    /// <summary>Ventas nuevas (sin <c>IdVentasPadre</c>) del mes actual cobradas en el período.</summary>
    public int VentasMesActualCobradas { get; init; }

    /// <summary>Ventas nuevas de meses anteriores cobradas en el período (primera cuota en el período).</summary>
    public int VentasMesesAnterioresCobradas { get; init; }

    /// <summary>Ventas nuevas cobradas y digitalizadas (con documento CodigoDigitalizacion).</summary>
    public int VentasCobradasDigitalizadas { get; init; }

    /// <summary>Upgrades del mes actual cobrados en el período (venta con <c>IdVentasPadre</c> no nulo).</summary>
    public int UpgradesMesActualCobradas { get; init; }

    /// <summary>Upgrades de meses anteriores cobrados en el período.</summary>
    public int UpgradesMesesAnterioresCobradas { get; init; }

    /// <summary>Upgrades cobrados y digitalizados.</summary>
    public int UpgradesCobradasDigitalizadas { get; init; }

    /// <summary>Puntos ganados por ventas nuevas (parámetros API sin tipo <c>UPGRADE</c>).</summary>
    public int PuntosGanadosVentas { get; init; }

    /// <summary>Puntos ganados por upgrades (<c>IdVentasPadre</c> no nulo; parámetros con <c>TipoParametro</c> <c>UPGRADE</c>).</summary>
    public int PuntosGanadosUpgrades { get; init; }

    /// <summary>Puntos ganados del plan (ventas + upgrades).</summary>
    public int PuntosGanadosPlan { get; init; }

    /// <summary>Puntos por ventas cobradas y digitalizadas en este plan. Se suma en orquestador para TotalPuntosNexsa.</summary>
    public int TotalPuntosDigitalizadosPlan { get; init; }

    /// <summary>
    /// Indica si el plan/producto agregado admite upgrades (parametrización; p. ej. Familia Protegida Plus).
    /// </summary>
    public bool HasUpgrade { get; init; }
}
