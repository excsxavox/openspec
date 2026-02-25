namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Contexto de lugar aplicado en la consulta de ventas.
/// Indica si el filtro fue por un solo lugar o por el lugar y sus sucursales hijas.
/// </summary>
/// <param name="IdLugar">Identificador del lugar filtrado (null si no se aplicó filtro por lugar).</param>
/// <param name="EsSoloEsteLugar">True si solo se muestran ventas de ese lugar; false si se incluyen ventas del lugar y de sus sucursales hijas.</param>
/// <param name="Descripcion">Descripción legible del alcance del filtro por lugar.</param>
public record ContextoLugarVentasDto(
    Guid? IdLugar,
    bool EsSoloEsteLugar,
    string Descripcion
);
