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
    /// Puntos resueltos desde filas <c>Tipo=PUNTO</c> con <c>Parametro=CANTIDAD</c>: se recorre el CSV de <c>RelacionId</c> de la agrupación en orden y se toma el primer id
    /// que coincida con <c>NUMERO_PUNTOS</c> (si no hay, <c>NUMERO_PUNTOS_UPGRADE</c>); <c>null</c> si no se pudo resolver.
    /// </summary>
    public decimal? Multiplicador { get; set; }
}
