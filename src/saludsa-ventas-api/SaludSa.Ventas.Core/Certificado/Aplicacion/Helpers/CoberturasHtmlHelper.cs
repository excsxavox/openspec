using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para extraer y transformar HTML de coberturas desde un PlanDetalle del catálogo.
/// </summary>
public static partial class CoberturasHtmlHelper
{
    /// <summary>
    /// Obtiene el HTML de coberturas procesado desde un PlanDetalle.
    /// Prioriza HtmlCoberturas del catálogo; si no existe, convierte la lista de coberturas a filas HTML.
    /// </summary>
    /// <param name="planDetalle">Detalle del plan obtenido del catálogo (puede ser null)</param>
    /// <returns>HTML de filas de coberturas o null si no hay datos</returns>
    public static string? ObtenerHtmlCoberturasDesde(PlanDetalle? planDetalle)
    {
        if (planDetalle == null)
            return null;

        if (!string.IsNullOrWhiteSpace(planDetalle.HtmlCoberturas))
            return ExtraerFilasTablaCoberturas(planDetalle.HtmlCoberturas);

        if (planDetalle.Coberturas is { Count: > 0 })
            return ConvertirCoberturasAHtml(planDetalle.Coberturas);

        return null;
    }

    /// <summary>
    /// Extrae las filas de una tabla de coberturas HTML, eliminando headers y thead.
    /// </summary>
    /// <param name="htmlCoberturas">HTML completo de la tabla de coberturas</param>
    /// <returns>HTML con solo las filas de datos (sin thead ni headers)</returns>
    public static string ExtraerFilasTablaCoberturas(string htmlCoberturas)
    {
        if (string.IsNullOrWhiteSpace(htmlCoberturas))
            return string.Empty;

        try
        {
            var htmlLimpio = EliminarTheadRegex().Replace(htmlCoberturas.Trim(), "");
            return ExtraerFilasDelContenido(htmlLimpio);
        }
        catch
        {
            return htmlCoberturas.Trim();
        }
    }

    /// <summary>
    /// Convierte una lista de coberturas a filas HTML de tabla con formato estándar.
    /// </summary>
    /// <param name="coberturas">Lista de coberturas del plan</param>
    /// <returns>HTML con filas tr/td para cada cobertura</returns>
    private static string ConvertirCoberturasAHtml(List<Cobertura> coberturas)
    {
        var sb = new StringBuilder();

        foreach (var cobertura in coberturas)
        {
            sb.Append("<tr>");
            sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt;\">{WebUtility.HtmlEncode(cobertura.Nombre)}</td>");
            sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; text-align: center;\">{WebUtility.HtmlEncode(cobertura.Limite)}</td>");

            if (!string.IsNullOrWhiteSpace(cobertura.AseguradoCubierto))
            {
                sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; text-align: center;\">{WebUtility.HtmlEncode(cobertura.AseguradoCubierto)}</td>");
            }

            sb.Append("</tr>");
        }

        return sb.ToString();
    }

    /// <summary>
    /// Extrae las filas de datos del contenido HTML, priorizando el contenido dentro de tbody.
    /// </summary>
    /// <param name="html">HTML sin thead del cual extraer las filas</param>
    /// <returns>HTML con solo las filas de datos</returns>
    private static string ExtraerFilasDelContenido(string html)
    {
        var tbodyMatch = TbodyRegex().Match(html);
        var contenido = tbodyMatch.Success ? tbodyMatch.Groups[1].Value.Trim() : html;
        return ExtraerFilasSinHeaders(contenido);
    }

    /// <summary>
    /// Filtra las filas HTML eliminando aquellas que contienen encabezados (th).
    /// </summary>
    /// <param name="contenido">HTML con filas tr a filtrar</param>
    /// <returns>HTML con solo las filas que no contienen th</returns>
    private static string ExtraerFilasSinHeaders(string contenido)
    {
        var filas = TrRegex().Matches(contenido);

        if (filas.Count == 0)
            return contenido;

        var filasSinHeaders = filas.Cast<Match>()
            .Where(fila => !fila.Value.Contains("<th", StringComparison.OrdinalIgnoreCase))
            .Select(fila => fila.Value)
            .ToList();

        var resultado = string.Join(string.Empty, filasSinHeaders);
        return !string.IsNullOrEmpty(resultado) ? resultado : contenido;
    }

    [GeneratedRegex(@"<thead[^>]*>.*?</thead>", RegexOptions.Singleline | RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex EliminarTheadRegex();

    [GeneratedRegex(@"<tbody[^>]*>(.*?)</tbody>", RegexOptions.Singleline | RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TbodyRegex();

    [GeneratedRegex(@"<tr[^>]*>.*?</tr>", RegexOptions.Singleline | RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TrRegex();
}
