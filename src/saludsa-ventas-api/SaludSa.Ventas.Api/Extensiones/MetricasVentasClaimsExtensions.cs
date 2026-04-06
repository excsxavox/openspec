using System.Security.Claims;

namespace SaludSa.Ventas.Api.Extensiones;

/// <summary>
/// Extrae códigos de componente del token JWT para resolver el perfil de métricas de ventas.
/// </summary>
public static class MetricasVentasClaimsExtensions
{
    /// <summary>
    /// Claim agregado (p. ej. por API Gateway o autenticación) con lista separada por comas de códigos de componente del menú.
    /// </summary>
    public const string ClaimCodigosComponentesMenu = "codigos_componentes_menu";

    /// <summary>
    /// Claim repetible por cada código de componente visible para el usuario.
    /// </summary>
    public const string ClaimCodigoComponente = "codigo_componente";

    /// <summary>
    /// Obtiene los códigos de componente a partir de los claims del usuario autenticado.
    /// </summary>
    public static IReadOnlyList<string> ObtenerCodigosComponenteParaMetricasVentas(this ClaimsPrincipal? usuario)
    {
        if (usuario == null)
        {
            return Array.Empty<string>();
        }

        var lista = new List<string>();

        var agregado = usuario.FindFirst(ClaimCodigosComponentesMenu)?.Value;
        if (!string.IsNullOrWhiteSpace(agregado))
        {
            lista.Add(agregado);
        }

        lista.AddRange(usuario.FindAll(ClaimCodigoComponente).Select(c => c.Value));

        return lista;
    }
}
