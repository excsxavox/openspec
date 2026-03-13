using System.Text;
using System.Text.Encodings.Web;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el embed token de un reporte Power BI.
/// Devuelve EmbedUrl + EmbedToken listos para usar con powerbi-client en el frontend.
/// </summary>
public class ObtenerEmbedTokenPowerBiCasoDeUso : IObtenerEmbedTokenPowerBiCasoDeUso
{
    private readonly IPowerBiEmbedServicio _servicio;

    /// <summary>
    /// Inicializa el caso de uso con el servicio de embed de Power BI.
    /// </summary>
    public ObtenerEmbedTokenPowerBiCasoDeUso(IPowerBiEmbedServicio servicio)
    {
        _servicio = servicio ?? throw new ArgumentNullException(nameof(servicio));
    }

    /// <summary>
    /// Genera el embed token para el reporte indicado por su clave de configuración.
    /// </summary>
    /// <param name="reporteKey">
    /// Clave del reporte en PowerBi:Reportes.
    /// Valores válidos: adm_indicadores, grc_indicadores, ven_indicadores.
    /// </param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>DTO con los datos de embed listos para el cliente.</returns>
    public Task<PowerBiEmbedDto> EjecutarAsync(string reporteKey, CancellationToken cancellationToken = default)
        => _servicio.ObtenerEmbedAsync(reporteKey, cancellationToken);

    /// <summary>
    /// Genera la página HTML con el reporte Power BI embebido.
    /// Los valores del DTO se codifican para prevenir XSS (S5131).
    /// </summary>
    /// <param name="dto">DTO con los datos de embed.</param>
    /// <returns>HTML completo listo para servir al navegador.</returns>
    public string GenerarPaginaHtml(PowerBiEmbedDto dto)
    {
        var html = new StringBuilder();

        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html lang=\"es\">");
        html.AppendLine("<head>");
        html.AppendLine("    <meta charset=\"utf-8\" />");
        html.AppendLine("    <title>Reporte Power BI</title>");
        html.AppendLine("    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
        html.AppendLine("    <style>");
        html.AppendLine("        html, body { height: 100%; margin: 0; padding: 0; }");
        html.AppendLine("        body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Arial, sans-serif; background-color: #f5f5f7; }");
        html.AppendLine("        #reportContainer {");
        html.AppendLine("            width: 100%;");
        html.AppendLine("            height: 100vh;");
        html.AppendLine("            box-sizing: border-box;");
        html.AppendLine("        }");
        html.AppendLine("    </style>");
        html.AppendLine("    <script src=\"https://cdn.jsdelivr.net/npm/powerbi-client@2.23.0/dist/powerbi.min.js\"></script>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine("    <div id=\"reportContainer\"></div>");
        html.AppendLine("    <script>");
        html.AppendLine("        (function () {");
        html.AppendLine("            var models = window['powerbi-client'].models;");
        html.AppendLine("            var config = {");
        html.AppendLine("                type: 'report',");
        html.AppendLine("                tokenType: models.TokenType.Embed,");
        html.AppendLine("                accessToken: '" + JavaScriptEncoder.Default.Encode(dto.EmbedToken ?? string.Empty) + "',");
        html.AppendLine("                embedUrl: '" + JavaScriptEncoder.Default.Encode(dto.EmbedUrl ?? string.Empty) + "',");
        html.AppendLine("                id: '" + JavaScriptEncoder.Default.Encode(dto.ReportId?.ToString() ?? string.Empty) + "',");
        html.AppendLine("                settings: {");
        html.AppendLine("                    panes: {");
        html.AppendLine("                        filters: { visible: false },");
        html.AppendLine("                        pageNavigation: { visible: true }");
        html.AppendLine("                    },");
        html.AppendLine("                    navContentPaneEnabled: true");
        html.AppendLine("                }");
        html.AppendLine("            };");
        html.AppendLine();
        html.AppendLine("            var container = document.getElementById('reportContainer');");
        html.AppendLine("            var powerbi = new window['powerbi-client'].service.Service(");
        html.AppendLine("                window['powerbi-client'].factories.hpmFactory,");
        html.AppendLine("                window['powerbi-client'].factories.wpmpFactory,");
        html.AppendLine("                window['powerbi-client'].factories.routerFactory");
        html.AppendLine("            );");
        html.AppendLine();
        html.AppendLine("            powerbi.embed(container, config);");
        html.AppendLine("        })();");
        html.AppendLine("    </script>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");

        return html.ToString();
    }
}
