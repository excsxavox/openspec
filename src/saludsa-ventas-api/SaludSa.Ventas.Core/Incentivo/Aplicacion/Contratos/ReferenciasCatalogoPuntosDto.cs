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

    /// <summary>
    /// Puntos por venta nueva según la primera fila <c>PUNTO</c> / <c>NUMERO_PUNTOS</c> enlazada por <c>RelacionId</c> de la agrupación;
    /// <c>null</c> si no se pudo resolver.
    /// </summary>
    public decimal? Multiplicador { get; set; }
}
