namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Mapas de puntos por plan, por grupo de producto y por producto (incentivo por agencia) y meta opcional,
/// precargados para calcular puntos de venta realizada en listados de ventas con cliente.
/// </summary>
public sealed class ParametrosPuntosVentaRealizada
{
    /// <summary>Instancia sin puntos ni meta (fallback cuando no hay parametrización aplicable).</summary>
    public static readonly ParametrosPuntosVentaRealizada Vacio = new(
        new Dictionary<int, decimal>(),
        new Dictionary<int, decimal>(),
        new Dictionary<int, decimal>(),
        new Dictionary<int, decimal>(),
        new Dictionary<int, decimal>(),
        new Dictionary<int, decimal>(),
        null);

    /// <summary>
    /// Inicializa los mapas de puntos y la meta opcional de nivel 1.
    /// </summary>
    /// <param name="puntosVentaNueva">Puntos por <c>IdPlan</c> para venta nueva.</param>
    /// <param name="puntosUpgrade">Puntos por <c>IdPlan</c> para upgrade.</param>
    /// <param name="puntosVentaNuevaPorGrupoProducto">Puntos por grupo de producto para venta nueva.</param>
    /// <param name="puntosUpgradePorGrupoProducto">Puntos por grupo de producto para upgrade.</param>
    /// <param name="puntosVentaNuevaPorProducto">Puntos por <c>IdProducto</c> para venta nueva.</param>
    /// <param name="puntosUpgradePorProducto">Puntos por <c>IdProducto</c> para upgrade.</param>
    /// <param name="metaPuntosNivel1">Meta de puntos gerente nivel 1 si existe en parámetros; null si no aplica.</param>
    public ParametrosPuntosVentaRealizada(
        Dictionary<int, decimal> puntosVentaNueva,
        Dictionary<int, decimal> puntosUpgrade,
        Dictionary<int, decimal> puntosVentaNuevaPorGrupoProducto,
        Dictionary<int, decimal> puntosUpgradePorGrupoProducto,
        Dictionary<int, decimal> puntosVentaNuevaPorProducto,
        Dictionary<int, decimal> puntosUpgradePorProducto,
        decimal? metaPuntosNivel1)
    {
        PuntosVentaNueva = puntosVentaNueva;
        PuntosUpgrade = puntosUpgrade;
        PuntosVentaNuevaPorGrupoProducto = puntosVentaNuevaPorGrupoProducto;
        PuntosUpgradePorGrupoProducto = puntosUpgradePorGrupoProducto;
        PuntosVentaNuevaPorProducto = puntosVentaNuevaPorProducto;
        PuntosUpgradePorProducto = puntosUpgradePorProducto;
        MetaPuntosNivel1 = metaPuntosNivel1;
    }

    /// <summary>Puntos por plan para venta nueva.</summary>
    public Dictionary<int, decimal> PuntosVentaNueva { get; }

    /// <summary>Puntos por plan para upgrade.</summary>
    public Dictionary<int, decimal> PuntosUpgrade { get; }

    /// <summary>Puntos por grupo de producto para venta nueva.</summary>
    public Dictionary<int, decimal> PuntosVentaNuevaPorGrupoProducto { get; }

    /// <summary>Puntos por grupo de producto para upgrade.</summary>
    public Dictionary<int, decimal> PuntosUpgradePorGrupoProducto { get; }

    /// <summary>Puntos por producto para venta nueva.</summary>
    public Dictionary<int, decimal> PuntosVentaNuevaPorProducto { get; }

    /// <summary>Puntos por producto para upgrade.</summary>
    public Dictionary<int, decimal> PuntosUpgradePorProducto { get; }

    /// <summary>Meta de puntos nivel 1 desde parametrización, si existe.</summary>
    public decimal? MetaPuntosNivel1 { get; }
}
