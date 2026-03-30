using System.Text.Json.Serialization;

namespace Reportes.Aplicacion.DTOs;

/// <summary>
/// Identificadores de un plan para generar una pestaña dedicada en la exportación de detalle de liquidación
/// cuando <c>todosPorHoja</c> es <c>true</c>.
/// </summary>
public sealed class FacturacionDetalleLiquidacionPlanPorHojaDto
{
    /// <summary>
    /// Identificador del plan de producto.
    /// </summary>
    [JsonPropertyName("planId")]
    public int PlanId { get; set; }

    /// <summary>
    /// Nombre visible del plan (nombre de la hoja Excel).
    /// </summary>
    [JsonPropertyName("nombrePlan")]
    public string? NombrePlan { get; set; }

    /// <summary>
    /// Identificador del grupo de producto.
    /// </summary>
    [JsonPropertyName("grupoProductoId")]
    public int GrupoProductoId { get; set; }

    /// <summary>
    /// Identificador del producto.
    /// </summary>
    [JsonPropertyName("productoId")]
    public int ProductoId { get; set; }
}
