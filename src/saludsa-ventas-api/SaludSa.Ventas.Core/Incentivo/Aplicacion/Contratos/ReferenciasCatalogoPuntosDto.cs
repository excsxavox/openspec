namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Referencia de catálogo o exclusión para etiquetas de UI en informes por puntos.
/// </summary>
public class ReferenciasCatalogoPuntosDto
{
    /// <summary>Valor de catálogo (p. ej. id de grupo de producto).</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Texto mostrado en interfaz.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Discriminador del tipo de parámetro (catálogo, exclusión, etc.).</summary>
    public string TipoParametro { get; set; } = string.Empty;
}
