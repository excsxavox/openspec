namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para gestionar la marca de agua y el número de certificado en el HTML generado.
/// La marca de agua se aplica a todos los certificados excepto los que están en estado PREVENTA.
/// </summary>
public class ServicioMarcaAgua : IServicioMarcaAgua
{
    private const string ESTADO_PREVENTA = "PREVENTA";

    /// <summary>
    /// Patrones de texto que representan el placeholder del número de certificado en las plantillas HTML.
    /// Contempla las distintas variantes de formato utilizadas en las plantillas de Affinity
    /// </summary>
    private static readonly string[] PatronesNumeroCertificado =
    [
        "Nro. de Certificado: __________",
        "Nro. de Certificado:__________",
        "Nro de Certificado: __________",
        "Nro de Certificado:__________",
        "N° de Certificado: __________",
        "N° de Certificado:__________",
        "No. de Certificado: __________",
        "No. de Certificado:__________"
    ];

    /// <inheritdoc />
    public string ReemplazarNumeroCertificado(string html, string? numeroCertificado)
    {
        if (string.IsNullOrEmpty(html) || string.IsNullOrWhiteSpace(numeroCertificado))
            return html;

        var resultado = html;
        foreach (var patron in PatronesNumeroCertificado)
        {
            if (resultado.Contains(patron, StringComparison.OrdinalIgnoreCase))
            {
                resultado = resultado.Replace(
                    patron,
                    $"Nro. de Certificado: {numeroCertificado}",
                    StringComparison.OrdinalIgnoreCase);
            }
        }

        return resultado;
    }

    /// <inheritdoc />
    public string AplicarMarcaAguaSiCorresponde(string html, string? estadoVentaCodigo, string urlMarcaAgua)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        if (EsPreventa(estadoVentaCodigo))
            return html;

        if (string.IsNullOrWhiteSpace(urlMarcaAgua))
            return html;

        return InsertarMarcaAgua(html, urlMarcaAgua);
    }

    /// <summary>
    /// Determina si el estado de la venta corresponde a PREVENTA
    /// </summary>
    /// <param name="estadoVentaCodigo">Código del estado de la venta</param>
    /// <returns>True si el estado es PREVENTA, false en caso contrario</returns>
    private static bool EsPreventa(string? estadoVentaCodigo) =>
        !string.IsNullOrWhiteSpace(estadoVentaCodigo) &&
        estadoVentaCodigo.Equals(ESTADO_PREVENTA, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Inserta el CSS y la imagen de marca de agua en el HTML del certificado
    /// </summary>
    /// <param name="html">HTML del certificado</param>
    /// <param name="urlMarcaAgua">URL de la imagen de marca de agua</param>
    /// <returns>HTML con el CSS de posicionamiento y la imagen de marca de agua insertados</returns>
    private static string InsertarMarcaAgua(string html, string urlMarcaAgua)
    {
        var cssMarcaAgua = $@"
<style>
.marca-agua-preventa {{
    position: fixed;
    top: 50%;
    left: 50%;
    transform: translate(-50%, -50%);
    opacity: 0.3;
    z-index: -1;
    pointer-events: none;
    width: 400px;
    height: auto;
}}
body {{
    position: relative;
    z-index: 1;
}}
@media print {{
    .marca-agua-preventa {{
        position: fixed;
        top: 50%;
        left: 50%;
        transform: translate(-50%, -50%);
        opacity: 0.3;
        z-index: -1;
        -webkit-print-color-adjust: exact;
        print-color-adjust: exact;
    }}
    body {{
        position: relative;
        z-index: 1;
    }}
}}
</style>";

        var imgMarcaAgua = $@"<img src=""{urlMarcaAgua}"" class=""marca-agua-preventa"" alt=""PREVENTA"" />";

        var resultado = InsertarCss(html, cssMarcaAgua);
        resultado = InsertarImagen(resultado, imgMarcaAgua);

        return resultado;
    }

    /// <summary>
    /// Inserta el bloque CSS en la ubicación apropiada del HTML.
    /// Prioriza insertar dentro de un tag head existente, luego dentro de html, o al inicio del documento
    /// </summary>
    /// <param name="html">HTML del certificado</param>
    /// <param name="css">Bloque CSS a insertar</param>
    /// <returns>HTML con el CSS insertado en la ubicación correcta</returns>
    private static string InsertarCss(string html, string css)
    {
        if (html.Contains("<head>", StringComparison.OrdinalIgnoreCase))
            return html.Replace("<head>", $"<head>{css}", StringComparison.OrdinalIgnoreCase);

        if (html.Contains("<html>", StringComparison.OrdinalIgnoreCase))
            return html.Replace("<html>", $"<html><head>{css}</head>", StringComparison.OrdinalIgnoreCase);

        return css + html;
    }

    /// <summary>
    /// Inserta el tag de imagen de marca de agua después del tag de apertura del body.
    /// Si no existe un tag body, agrega la imagen al final del HTML
    /// </summary>
    /// <param name="html">HTML del certificado</param>
    /// <param name="imgTag">Tag HTML de la imagen de marca de agua</param>
    /// <returns>HTML con la imagen de marca de agua insertada</returns>
    private static string InsertarImagen(string html, string imgTag)
    {
        if (html.Contains("<body", StringComparison.OrdinalIgnoreCase))
        {
            var indexBodyCierre = html.IndexOf('>', html.IndexOf("<body", StringComparison.OrdinalIgnoreCase));
            if (indexBodyCierre > 0)
                return html.Insert(indexBodyCierre + 1, imgTag);
        }

        return html + imgTag;
    }
}
