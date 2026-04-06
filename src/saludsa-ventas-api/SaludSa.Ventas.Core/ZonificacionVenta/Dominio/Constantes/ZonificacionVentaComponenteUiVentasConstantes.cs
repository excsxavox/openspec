namespace SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Constantes;

/// <summary>
/// Códigos de <c>ComponenteUI</c> usados para armar la columna <c>CodigoPerfil</c> en <c>ZonificacionVenta</c>
/// a partir de los permisos del usuario bajo la raíz de ventas.
/// </summary>
public static class ZonificacionVentaComponenteUiVentasConstantes
{
    /// <summary>Componente raíz del módulo de ventas en menú.</summary>
    public const string CodigoComponenteRaizVentas = "VENTAS";

    /// <summary>Perfil gerente (hijo de <see cref="CodigoComponenteRaizVentas"/>).</summary>
    public const string CodigoGerente = "GERENTE";

    /// <summary>Perfil comisiona (hijo de <see cref="CodigoComponenteRaizVentas"/>).</summary>
    public const string CodigoComisiona = "COMISIONA";

    /// <summary>Perfil vendedor (hijo de <see cref="CodigoComponenteRaizVentas"/>).</summary>
    public const string CodigoVendedor = "VENDEDOR";
}
