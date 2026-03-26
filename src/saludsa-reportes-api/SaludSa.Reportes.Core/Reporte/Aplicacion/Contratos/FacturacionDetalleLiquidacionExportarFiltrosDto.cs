using System.Text.Json.Serialization;

namespace Reportes.Aplicacion.DTOs;

/// <summary>
/// Filtros del body <c>filtros</c> al exportar el libro Excel de detalle de liquidación (facturación).
/// Mismos criterios que <see cref="LiquidacionTotalesCabeceraConsultaRequest"/> más el modo por producto.
/// </summary>
public sealed class FacturacionDetalleLiquidacionExportarFiltrosDto
{
    /// <summary>
    /// Fecha hasta obligatoria (dd/MM/yyyy), igual que en consultas de facturación.
    /// </summary>
    [JsonPropertyName("fechaHasta")]
    public string FechaHasta { get; set; } = string.Empty;

    /// <summary>
    /// Fecha desde opcional (dd/MM/yyyy).
    /// </summary>
    [JsonPropertyName("fechaDesde")]
    public string? FechaDesde { get; set; }

    /// <summary>
    /// Identificadores de producto (opcional).
    /// </summary>
    [JsonPropertyName("productos")]
    public List<string>? Productos { get; set; }

    /// <summary>
    /// Identificadores de plan (opcional).
    /// </summary>
    [JsonPropertyName("planes")]
    public List<string>? Planes { get; set; }

    /// <summary>
    /// Identificadores de sponsor (opcional).
    /// </summary>
    [JsonPropertyName("sponsors")]
    public List<string>? Sponsors { get; set; }

    /// <summary>
    /// Identificadores de grupo de producto (opcional).
    /// </summary>
    [JsonPropertyName("grupoProducto")]
    public List<string>? GrupoProducto { get; set; }

    /// <summary>
    /// Si es <c>true</c>, layout por producto (pendiente). Si es <c>false</c>, libro consolidado estándar.
    /// </summary>
    [JsonPropertyName("reportePorProducto")]
    public bool ReportePorProducto { get; set; }

    /// <summary>
    /// Si es <c>true</c>, el Excel incluye la pestaña "Consolidado" (filtros generales) y una pestaña por cada ítem de <see cref="PlanesPorHoja"/>.
    /// La lista <see cref="PlanesPorHoja"/> solo se interpreta cuando este valor es <c>true</c>.
    /// </summary>
    [JsonPropertyName("todosPorHoja")]
    public bool TodosPorHoja { get; set; }

    /// <summary>
    /// Planes para los que se genera una hoja adicional (mismo cuerpo del reporte filtrado por plan, producto y grupo).
    /// Solo aplica si <see cref="TodosPorHoja"/> es <c>true</c>.
    /// </summary>
    [JsonPropertyName("planesPorHoja")]
    public List<FacturacionDetalleLiquidacionPlanPorHojaDto>? PlanesPorHoja { get; set; }
}
