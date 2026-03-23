namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Cadenas y valores fijos para el reporte Detalle de Pagos Grupales (evita literales repetidos).
/// </summary>
internal static class DetallePagosGrupalesConstantes
{
    /// <summary>Valor de producto para la fila de totales generales.</summary>
    internal const string ProductoTotal = "TOTAL";

    /// <summary>Plan vacío en la fila de totales generales.</summary>
    internal const string PlanProductoTotalVacio = "";

    /// <summary>Fecha de cancelación sentinela en origen (sin cancelación).</summary>
    internal static readonly DateTime FechaCancelacionSinCancelacion = new(1900, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
}
