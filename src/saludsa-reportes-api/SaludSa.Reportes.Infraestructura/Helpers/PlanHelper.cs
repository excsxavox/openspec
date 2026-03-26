namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Utilidades para normalizar valores de plan provenientes del datalake.
/// </summary>
internal static class PlanHelper
{
    /// <summary>
    /// Valor que indica que el producto no tiene plan asignado en el datalake.
    /// </summary>
    public const string ProductoSinPlan = "PRODUCTO SIN PLAN";

    /// <summary>
    /// Normaliza el plan: cuando la BD devuelve "PRODUCTO SIN PLAN", se reemplaza por el nombre del producto.
    /// </summary>
    public static string? NormalizarPlanProducto(string? plan, string? producto)
    {
        if (string.IsNullOrWhiteSpace(plan))
            return plan;
        return string.Equals(plan.Trim(), ProductoSinPlan, StringComparison.OrdinalIgnoreCase)
            ? producto
            : plan;
    }
}
