using System.Security.Claims;
using Microsoft.AspNetCore.Http;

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
    /// Header opcional enviado por la SPA con los <c>id</c> del menú visible (mismos códigos de componente UI),
    /// porque el access token emitido por autenticación aún no incluye <see cref="ClaimCodigosComponentesMenu"/> ni <see cref="ClaimCodigoComponente"/>.
    /// </summary>
    public const string HeaderCodigosComponenteMenu = "X-Nexsa-Codigos-Componente-Menu";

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

    /// <summary>
    /// Combina códigos desde JWT y desde el header <see cref="HeaderCodigosComponenteMenu"/> (CSV de ids de menú).
    /// </summary>
    public static IReadOnlyList<string> ObtenerCodigosComponenteMenuParaMetricasVentas(
        this ClaimsPrincipal? usuario,
        IHeaderDictionary? requestHeaders)
    {
        var lista = new List<string>(usuario.ObtenerCodigosComponenteParaMetricasVentas());
        if (requestHeaders is null)
        {
            return lista;
        }

        if (requestHeaders.TryGetValue(HeaderCodigosComponenteMenu, out var desdeHeader))
        {
            var csv = desdeHeader.ToString();
            if (!string.IsNullOrWhiteSpace(csv))
            {
                lista.Add(csv);
            }
        }

        return lista;
    }
}
