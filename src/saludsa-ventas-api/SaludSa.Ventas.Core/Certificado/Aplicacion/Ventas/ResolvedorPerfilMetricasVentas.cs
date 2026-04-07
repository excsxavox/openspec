using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Constantes;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Implementación pura del resolvedor de perfil para métricas de ventas.
/// </summary>
public sealed class ResolvedorPerfilMetricasVentas : IResolvedorPerfilMetricasVentas
{
    private static readonly char[] SeparadoresCodigos = { ',', ';', '|' };

    /// <inheritdoc />
    public MetricasVentasPerfilResuelto Resolver(IReadOnlyList<string> codigosComponente)
    {
        var conjunto = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in codigosComponente)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            foreach (var parte in raw.Split(SeparadoresCodigos, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!string.IsNullOrEmpty(parte))
                {
                    conjunto.Add(parte);
                }
            }
        }

        if (conjunto.Contains(CodigosComponenteVentasMetricasConstantes.Gerente))
        {
            return MetricasVentasPerfilResuelto.Gerente;
        }

        if (conjunto.Contains(CodigosComponenteVentasMetricasConstantes.Vendedor))
        {
            return MetricasVentasPerfilResuelto.Vendedor;
        }

        if (conjunto.Contains(CodigosComponenteVentasMetricasConstantes.Comisiona))
        {
            return MetricasVentasPerfilResuelto.Comisiona;
        }

        return MetricasVentasPerfilResuelto.Desconocido;
    }
}
