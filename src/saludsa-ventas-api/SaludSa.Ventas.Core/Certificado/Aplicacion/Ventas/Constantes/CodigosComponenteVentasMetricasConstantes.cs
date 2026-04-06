namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Constantes;

/// <summary>
/// Códigos de componente de menú/perfil usados para decidir el tipo de métricas del dashboard de ventas.
/// Deben alinearse con los códigos configurados en el módulo Ventas del perfil (ej. GERENTE, VENDEDOR, COMISIONA).
/// </summary>
public static class CodigosComponenteVentasMetricasConstantes
{
    /// <summary>Código de componente gerente de agencia.</summary>
    public const string Gerente = "GERENTE";

    /// <summary>Código de componente vendedor/asesor.</summary>
    public const string Vendedor = "VENDEDOR";

    /// <summary>Código de componente comisiona (mismas métricas extendidas que vendedor/asesor).</summary>
    public const string Comisiona = "COMISIONA";
}
