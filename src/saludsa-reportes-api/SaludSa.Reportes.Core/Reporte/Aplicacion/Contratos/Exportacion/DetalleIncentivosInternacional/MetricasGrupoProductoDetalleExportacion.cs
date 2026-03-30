namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Métricas exportadas para un grupo de producto (cuatro subcolumnas del detalle internacional).
/// </summary>
public readonly struct MetricasGrupoProductoDetalleExportacion
{
    /// <summary>Inicializa las métricas.</summary>
    public MetricasGrupoProductoDetalleExportacion(
        int planesPagados,
        int planesRefacturacionOAnulados,
        int totalPuntos,
        int totalPuntosDigitalizados)
    {
        PlanesPagados = planesPagados;
        PlanesRefacturacionOAnulados = planesRefacturacionOAnulados;
        TotalPuntos = totalPuntos;
        TotalPuntosDigitalizados = totalPuntosDigitalizados;
    }

    /// <summary>Suma de ventas cobradas (mes actual y meses anteriores).</summary>
    public int PlanesPagados { get; }

    /// <summary>Upgrades cobrados (mes actual y meses anteriores) como proxy operativo de refacturación.</summary>
    public int PlanesRefacturacionOAnulados { get; }

    /// <summary>Puntos ganados del plan.</summary>
    public int TotalPuntos { get; }

    /// <summary>Puntos digitalizados del plan.</summary>
    public int TotalPuntosDigitalizados { get; }
}
