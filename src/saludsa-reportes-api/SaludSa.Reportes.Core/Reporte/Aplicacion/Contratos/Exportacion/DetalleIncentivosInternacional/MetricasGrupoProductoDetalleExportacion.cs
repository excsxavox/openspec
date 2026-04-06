namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Métricas exportadas para un grupo de producto (cinco subcolumnas del detalle internacional).
/// </summary>
public readonly struct MetricasGrupoProductoDetalleExportacion
{
    /// <summary>Inicializa las métricas.</summary>
    public MetricasGrupoProductoDetalleExportacion(
        int ventasMesActualCobradas,
        int ventasMesesAnterioresCobradas,
        int subTotalCobrosVentas,
        int ventasCobradasYDigitalizadas,
        int puntosGanadosPlan)
    {
        VentasMesActualCobradas = ventasMesActualCobradas;
        VentasMesesAnterioresCobradas = ventasMesesAnterioresCobradas;
        SubTotalCobrosVentas = subTotalCobrosVentas;
        VentasCobradasYDigitalizadas = ventasCobradasYDigitalizadas;
        PuntosGanadosPlan = puntosGanadosPlan;
    }

    /// <summary>Ventas nuevas cobradas con fecha de venta en el mes actual del período.</summary>
    public int VentasMesActualCobradas { get; }

    /// <summary>Ventas nuevas cobradas en el período con fecha de venta en meses anteriores.</summary>
    public int VentasMesesAnterioresCobradas { get; }

    /// <summary>Suma de ventas nuevas cobradas (mes actual y meses anteriores).</summary>
    public int SubTotalCobrosVentas { get; }

    /// <summary>Ventas y upgrades cobrados que además cumplen criterio de digitalización.</summary>
    public int VentasCobradasYDigitalizadas { get; }

    /// <summary>Puntos ganados del plan (ventas y upgrades) según regla del incentivo.</summary>
    public int PuntosGanadosPlan { get; }
}
