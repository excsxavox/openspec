using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto para resolver el perfil de métricas de ventas a partir de códigos de componente del menú/perfil.
/// </summary>
public interface IResolvedorPerfilMetricasVentas
{
    /// <summary>
    /// Resuelve el perfil. Prioridad: GERENTE, luego VENDEDOR, luego COMISIONA (misma métrica extendida que vendedor).
    /// </summary>
    /// <param name="codigosComponente">Códigos en mayúsculas o mixtos; se normalizan.</param>
    /// <returns>Perfil resuelto.</returns>
    MetricasVentasPerfilResuelto Resolver(IReadOnlyList<string> codigosComponente);
}
