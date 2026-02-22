using System.Text.RegularExpressions;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para procesamiento y limpieza de HTML de certificados.
/// Normaliza variables al formato canónico @variable y limpia residuos post-reemplazo.
/// </summary>
public partial class ServicioProcesamientoHtml : IServicioProcesamientoHtml
{
    private const string ANCHO_MINIMO_COLUMNA = "width: 50px";

    /// <inheritdoc />
    public string NormalizarHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        var resultado = LimpiarCaracteresEscapados(html);
        resultado = NormalizarVariablesAFormatoCanonico(resultado);

        return resultado.Trim();
    }

    /// <inheritdoc />
    public string LimpiarVariablesNoReemplazadas(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        try
        {
            // Solo limpiar variables de plantilla (@prm..., @directorio, etc.), no @ dentro de emails (ej. ECUICHAN@saludsa.com.ec)
            return VariablesNoReemplazadasRegex().Replace(html, match =>
            {
                var variable = match.Value.ToLowerInvariant();
                return EsPalabraReservadaCss(variable) ? match.Value : string.Empty;
            });
        }
        catch
        {
            return html;
        }
    }

    /// <summary>
    /// Determina si un token @palabra es una palabra reservada de CSS que no debe limpiarse.
    /// La regex solo captura variables de plantilla (@prm..., @directorio), no @ en emails.
    /// </summary>
    /// <param name="variable">Token en minúsculas capturado por la regex (ej: "@media", "@font")</param>
    /// <returns>True si el token es una palabra reservada de CSS, false en caso contrario</returns>
    private static bool EsPalabraReservadaCss(string variable) =>
        variable is "@media" or "@font" or "@keyframes" or "@import"
            or "@charset" or "@supports" or "@page" or "@layer";

    /// <inheritdoc />
    public string CorregirTablaFirmas(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        if (!html.Contains("Seguros Atlántida", StringComparison.OrdinalIgnoreCase) ||
            !html.Contains("Asegurado", StringComparison.OrdinalIgnoreCase))
        {
            return html;
        }

        var match = TablaFirmasRegex().Match(html);
        if (!match.Success)
            return html;

        var tablaNormalizada = NormalizarAnchosColumnas(match.Value);
        return html.Replace(match.Value, tablaNormalizada);
    }

    /// <summary>
    /// Limpia caracteres escapados del JSON que llegan en el HTML crudo de Affinity
    /// </summary>
    /// <param name="html">HTML crudo con caracteres escapados (\\r\\n, \\t, etc.)</param>
    /// <returns>HTML con caracteres escapados reemplazados por sus equivalentes reales</returns>
    private static string LimpiarCaracteresEscapados(string html)
    {
        var limpio = html
            .Replace("\\r\\n", "\n")
            .Replace("\\r", "\n")
            .Replace("\\n", "\n")
            .Replace("\\t", "\t")
            .Replace("\\\"", "\"")
            .Replace("\\'", "'");

        return SaltosLineaMultiplesRegex().Replace(limpio, "\n\n");
    }

    /// <summary>
    /// Convierte todas las variables al formato canónico @variable, eliminando corchetes.
    /// [@prmNombres] → @prmNombres, [@directorio] → @directorio
    /// </summary>
    /// <param name="html">HTML con variables en formato [@variable]</param>
    /// <returns>HTML con variables normalizadas al formato @variable</returns>
    private static string NormalizarVariablesAFormatoCanonico(string html)
    {
        return VariableConCorchetesRegex().Replace(html, "@$1");
    }

    /// <summary>
    /// Normaliza anchos de columnas pequeñas en la tabla de firmas
    /// </summary>
    /// <param name="tabla">HTML de la tabla de firmas con posibles anchos incorrectos</param>
    /// <returns>HTML de la tabla con anchos normalizados a un mínimo de 50px</returns>
    private static string NormalizarAnchosColumnas(string tabla)
    {
        if (string.IsNullOrEmpty(tabla))
            return tabla;

        var resultado = Width13PxRegex().Replace(tabla, ANCHO_MINIMO_COLUMNA);
        resultado = Width15PxRegex().Replace(resultado, ANCHO_MINIMO_COLUMNA);
        resultado = Width24PxRegex().Replace(resultado, ANCHO_MINIMO_COLUMNA);
        resultado = Width25PxRegex().Replace(resultado, ANCHO_MINIMO_COLUMNA);

        return resultado;
    }

    [GeneratedRegex(@"\[@(\w+)\]", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex VariableConCorchetesRegex();

    [GeneratedRegex(@"\n{3,}", RegexOptions.Multiline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SaltosLineaMultiplesRegex();

    /// <summary>
    /// Coincide solo con variables de plantilla (@prm..., @directorio, @direccion..., @img..., @values...) para no borrar @ que forman parte de emails (ej. usuario@dominio.com).
    /// </summary>
    [GeneratedRegex(@"@(?:prm\w+|directorio|direccion\w*|img\w*|values\w*)", RegexOptions.IgnoreCase | RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex VariablesNoReemplazadasRegex();

    [GeneratedRegex(@"(<table[^>]*>[\s\S]*?Seguros\s+Atlántida[\s\S]*?Asegurado[\s\S]*?</table>)", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TablaFirmasRegex();

    [GeneratedRegex(@"width:\s*13px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width13PxRegex();

    [GeneratedRegex(@"width:\s*15px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width15PxRegex();

    [GeneratedRegex(@"width:\s*24px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width24PxRegex();

    [GeneratedRegex(@"width:\s*25px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width25PxRegex();
}
