namespace SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

/// <summary>
/// Códigos del catálogo CLASIFICACION_TIPO_VENTA para resolver IdCatTipoVenta (GUID) en la venta.
/// </summary>
public static class TipoVentaCatalogoConstantes
{
    /// <summary>
    /// Código del catálogo maestro de tipo de venta (venta oficina / venta digital).
    /// </summary>
    public const string CodigoCatalogoTipoVenta = "CLASIFICACION_TIPO_VENTA";

    /// <summary>
    /// Código o valor del detalle que identifica "Venta oficina" en el catálogo CLASIFICACION_TIPO_VENTA.
    /// Se busca por CodigoVariable (Codigo del detalle) o Descripcion (Valor del detalle); en BD suele ser Valor = "VENTA OFICINA".
    /// Se usa en flujo Familia Protegida Nómina para persistir la venta como venta de oficina.
    /// </summary>
    public const string CodigoVariableVentaOficina = "VENTA OFICINA";
}
