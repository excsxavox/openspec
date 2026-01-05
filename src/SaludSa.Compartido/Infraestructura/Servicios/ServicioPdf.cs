using System.Runtime.Loader;
using DinkToPdf;
using DinkToPdf.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Compartido.Infraestructura.Servicios;

/// <summary>
/// Servicio para convertir HTML a PDF usando DinkToPdf
/// </summary>
public class ServicioPdf : IServicioPdf
{
    private readonly IConverter _converter;
    private readonly ILogger<ServicioPdf> _logger;
    private readonly OpcionesPdf _opcionesPorDefecto;
    private static bool _dllCargado = false;
    private static readonly object _lockObject = new object();

    public ServicioPdf(
        IConverter converter,
        ILogger<ServicioPdf> logger,
        IOptions<OpcionesPdf>? opcionesPdf = null)
    {
        _converter = converter;
        _logger = logger;
        _opcionesPorDefecto = opcionesPdf?.Value ?? new OpcionesPdf();
        
        // Cargar el DLL de wkhtmltopdf si aún no se ha cargado
        CargarLibreriaNativa();
    }

    /// <summary>
    /// Carga la librería nativa de wkhtmltopdf desde el directorio de salida
    /// </summary>
    private void CargarLibreriaNativa()
    {
        if (_dllCargado)
            return;

        lock (_lockObject)
        {
            if (_dllCargado)
                return;

            try
            {
                var baseDirectory = AppContext.BaseDirectory;
                var dllPath = Path.Combine(baseDirectory, "libwkhtmltox.dll");

                if (File.Exists(dllPath))
                {
                    _logger.LogInformation("Cargando librería nativa de wkhtmltopdf desde: {Ruta}", dllPath);
                    
                    // DinkToPdf carga automáticamente el DLL si está en el directorio de salida
                    // Solo verificamos que exista y registramos
                    _dllCargado = true;
                    _logger.LogInformation("Librería nativa de wkhtmltopdf lista para usar");
                }
                else
                {
                    _logger.LogWarning(
                        "No se encontró libwkhtmltox.dll en: {Ruta}. " +
                        "Asegúrate de que el archivo esté en el directorio de salida de la aplicación.",
                        dllPath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar la librería nativa de wkhtmltopdf");
            }
        }
    }

    public async Task<byte[]> ConvertirHtmlAPdfAsync(
        List<string> htmlPlantillas,
        OpcionesPdf? opciones = null,
        DateTime? fechaCertificado = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Convirtiendo {Total} plantilla(s) HTML a PDF. Tamaño promedio: {TamañoPromedio} caracteres",
                htmlPlantillas.Count,
                htmlPlantillas.Count > 0 ? (int)htmlPlantillas.Average(h => h.Length) : 0);

            // Usar opciones personalizadas si se proporcionan, sino las del appsettings.json
            var opcionesFinales = opciones ?? _opcionesPorDefecto;

            // Usar fecha del certificado si se proporciona, sino usar fecha actual
            var fechaParaFooter = fechaCertificado ?? DateTime.UtcNow;

            // Preparar HTML combinado con page-break entre plantillas
            var htmlCombinado = PrepararHtmlConPageBreaks(htmlPlantillas);

            // Configurar opciones de conversión
            var doc = new HtmlToPdfDocument
            {
                GlobalSettings = {
                    ColorMode = ColorMode.Color,
                    Orientation = opcionesFinales.Orientacion == "Landscape" 
                        ? Orientation.Landscape 
                        : Orientation.Portrait,
                    PaperSize = ObtenerTamanoPapel(opcionesFinales.TamanoPapel),
                    Margins = new MarginSettings
                    {
                        Top = opcionesFinales.MargenSuperior,
                        Right = opcionesFinales.MargenDerecho,
                        Bottom = opcionesFinales.MargenInferior,
                        Left = opcionesFinales.MargenIzquierdo
                    },
                    DPI = 96,
                    ImageDPI = 96,
                    ImageQuality = 100
                },
                Objects = {
                    new ObjectSettings
                    {
                        HtmlContent = htmlCombinado,
                        WebSettings = {
                            DefaultEncoding = "utf-8",
                            EnableIntelligentShrinking = true,
                            LoadImages = true,
                            PrintMediaType = true
                        },
                        HeaderSettings = opcionesFinales.IncluirHeader ? new HeaderSettings
                        {
                            FontSize = 9,
                            // wkhtmltopdf usa [page] y [toPage] con corchetes para páginas dinámicas
                            Right = PrepararTextoHeader(opcionesFinales.TextoHeader ?? "Página [page] de [toPage]"),
                            Line = true,
                            Spacing = 2.812
                        } : null,
                        FooterSettings = opcionesFinales.IncluirFooter ? new FooterSettings
                        {
                            FontSize = 9,
                            // Reemplazar [date] con la fecha del certificado formateada
                            Center = PrepararTextoFooter(opcionesFinales.TextoFooter ?? "Generado el [date]", fechaParaFooter),
                            Line = true,
                            Spacing = 2.812
                        } : null
                    }
                }
            };

            var pdfBytes = await Task.Run(
                () => _converter.Convert(doc),
                cancellationToken);

            _logger.LogInformation(
                "PDF generado exitosamente. Tamaño: {Tamaño} bytes, Total páginas: {Paginas}",
                pdfBytes.Length,
                htmlPlantillas.Count);

            return pdfBytes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al convertir HTML a PDF");
            throw;
        }
    }

    /// <summary>
    /// Prepara el HTML combinando todas las plantillas con page-break entre ellas
    /// Cada plantilla será una página separada en el PDF
    /// Inyecta CSS para controlar el tamaño de imágenes y evitar desbordamiento
    /// </summary>
    private string PrepararHtmlConPageBreaks(List<string> plantillas)
    {
        var sb = new System.Text.StringBuilder();
        
        // CSS para controlar tamaño de imágenes y evitar desbordamiento
        // Esto asegura que las imágenes grandes (como firmas) no afecten el cálculo de páginas
        var cssImagenes = @"
<style type=""text/css"">
  /* Justificación de textos - SOLO párrafos largos, NO listas ni elementos cortos */
  /* Aplicar justify solo a párrafos normales */
  p {
    text-align: justify !important;
  }
  /* Listas y elementos de lista NO justificar - mantener alineación izquierda */
  ul, ol, li, dl, dt, dd {
    text-align: left !important;
  }
  /* Elementos con texto corto (menos de 3 palabras) - alinear a la izquierda */
  /* Nota: No podemos usar :has() en wkhtmltopdf, así que aplicamos reglas generales */
  /* Párrafos dentro de listas o elementos cortos */
  li p, ul p, ol p, dt p, dd p {
    text-align: left !important;
  }
  /* Excepciones: títulos, encabezados y elementos específicos */
  h1, h2, h3, h4, h5, h6,
  .titulo, .header, .encabezado,
  [style*=""text-align: left""],
  [style*=""text-align: center""],
  [style*=""text-align: right""] {
    text-align: inherit !important;
  }
  /* Divs y spans - solo justificar si no tienen alineación específica */
  div:not([style*=""text-align""]),
  span:not([style*=""text-align""]) {
    /* No forzar justify en divs/span por defecto - respetar HTML original */
  }
  /* Tabla de coberturas - Ajustes específicos para formato correcto */
  table {
    width: 100% !important;
    border-collapse: collapse !important;
    margin: 10px 0 !important;
    table-layout: fixed !important;
  }
  /* Celdas de tabla de coberturas */
  table td, table th {
    padding: 8px 12px !important;
    border: 1px solid #000 !important;
    vertical-align: top !important;
    word-wrap: break-word !important;
    overflow-wrap: break-word !important;
  }
  /* Encabezados de tabla */
  table th {
    background-color: #f0f0f0 !important;
    font-weight: bold !important;
    text-align: center !important;
  }
  /* Primera columna (Coberturas) - más ancha y texto justificado */
  table td:first-child,
  table th:first-child {
    width: 50% !important;
    text-align: justify !important;
  }
  /* Segunda columna (Monto Asegurado) - centrada */
  table td:nth-child(2),
  table th:nth-child(2) {
    width: 25% !important;
    text-align: center !important;
  }
  /* Tercera columna (Asegurado Cubierto) - centrada */
  table td:nth-child(3),
  table th:nth-child(3) {
    width: 25% !important;
    text-align: center !important;
  }
  /* Filas de tabla - asegurar altura consistente */
  table tr {
    height: auto !important;
  }
  /* Asegurar que las celdas no se desborden pero permitan wrap */
  table td {
    overflow: visible !important;
    white-space: normal !important;
  }
  /* Ajustes para contenido de coberturas que viene como HTML directo */
  /* Si el HTML viene con divs o cajas en lugar de tabla tradicional */
  /* Buscar patrones comunes de coberturas en HTML directo */
  div[style*=""border""][style*=""padding""],
  div[style*=""background""][style*=""border""] {
    display: table-row !important;
  }
  /* Asegurar que las cajas de coberturas se alineen correctamente */
  div[style*=""border""] > div,
  div[style*=""border""] > span {
    display: table-cell !important;
    vertical-align: top !important;
  }
  /* Control de tamaño de imágenes para evitar desbordamiento - EXCLUIR firmas */
  /* NO aplicar a firmas para respetar width=""75%"" del HTML original */
  img:not([src*='firma']):not([src*='Firma']):not([src*='cliente']):not([src*='Cliente']),
  img[width]:not([src*='firma']):not([src*='Firma']):not([src*='cliente']):not([src*='Cliente']),
  img[height]:not([src*='firma']):not([src*='Firma']):not([src*='cliente']):not([src*='Cliente']),
  img[style]:not([src*='firma']):not([src*='Firma']):not([src*='cliente']):not([src*='Cliente']) {
    max-width: 100% !important;
    max-height: 200px !important;
    height: auto !important;
    width: auto !important;
    object-fit: contain !important;
    display: block !important;
    margin: 0 auto !important;
  }
  /* Estilos específicos SOLO para firma de Atlántida - MÍNIMAS modificaciones */
  /* Preservar width=""75%"" del HTML - solo límites máximos muy amplios para evitar desbordamiento */
  img[src*='firmaatlantida'],
  img[src*='FirmaAtlantida'] {
    /* Solo límites máximos muy amplios - NO forzar nada más */
    max-height: 100px !important;
    max-width: 300px !important;
    /* NO agregar display, object-fit, margin, padding - respetar HTML original completamente */
  }
  /* Estilos para firma del cliente - RESPETAR HTML ORIGINAL */
  /* COMENTADO: No forzar margin: 0 para preservar márgenes del HTML original
  img[src*='firma'],
  img[src*='Firma'],
  img[src*='cliente'],
  img[src*='Cliente'] {
    margin: 0 !important;
    padding: 0 !important;
    vertical-align: top !important;
  }
  */
  /* Controlar contenedores TD que pueden limitar el espacio */
  td {
    overflow: visible !important;
    word-wrap: break-word !important;
  }
  /* TD que contienen firmas - reducir line-height para minimizar espacio vertical */
  /* COMENTADO: wkhtmltopdf no soporta :has(), se aplica directamente en HTML inline
  td:has(img[src*='firma']),
  td:has(img[src*='Firma']) {
    line-height: 0.8 !important;
    font-size: 0 !important;
  }
  */
  /* Reducir line-height en TD que contienen firmas - aplicado directamente en HTML inline */
  /* COMENTADO: wkhtmltopdf puede no soportar :has(), así que aplicamos line-height directamente en el HTML
  td:has(img[src*='firma']),
  td:has(img[src*='Firma']) {
    line-height: 0.5 !important;
    font-size: 0 !important;
  }
  */
  /* TD que contienen firmas - RESPETAR HTML ORIGINAL, solo asegurar overflow visible */
  /* COMENTADO: No forzar margin: 0 para preservar márgenes negativos del HTML original
  td:has(img[src*='firma']),
  td:has(img[src*='Firma']),
  td:has(img[src*='cliente']),
  td:has(img[src*='Cliente']) {
    margin: 0 !important;
    padding: 0 !important;
    line-height: 0 !important;
    vertical-align: top !important;
  }
  */
  /* RESPETAR HTML ORIGINAL - Solo asegurar que las líneas hr se vean correctamente */
  /* COMENTADO: No forzar márgenes a 0 para preservar el diseño original
  td img[src*='firma'] + *,
  td img[src*='Firma'] + *,
  td img[src*='firma'] + hr,
  td img[src*='Firma'] + hr {
    margin-top: 0 !important;
    padding-top: 0 !important;
  }
  */
  /* Líneas horizontales - NORMALIZAR para que todas se vean iguales */
  hr {
    border: none !important;
    border-top: 1px solid #000 !important;
    height: 1px !important;
    margin: 0 !important;
    padding: 0 !important;
    line-height: 0 !important;
    /* Normalizar márgenes y padding para que todas las líneas se vean iguales */
  }
  /* COMENTADO: No forzar márgenes en elementos después de hr
  hr + * {
    margin-top: 0 !important;
    padding-top: 0 !important;
    line-height: 1 !important;
  }
  * + hr {
    margin-top: 0 !important;
    padding-top: 0 !important;
  }
  td:has(img[src*='firma']) + td,
  td:has(hr) {
    margin: 0 !important;
    padding: 0 !important;
    line-height: 1 !important;
  }
  */
  /* TD específicos que contienen firma de Atlántida - RESPETAR HTML ORIGINAL */
  /* COMENTADO: No forzar tamaños fijos para respetar width=""75%"" y márgenes negativos del HTML
  td img[src*='firmaatlantida'],
  td img[src*='FirmaAtlantida'] {
    max-height: 50px !important;
    max-width: 120px !important;
    height: 50px !important;
    width: 120px !important;
    object-fit: contain !important;
    display: block !important;
    margin: 0 !important;
    padding: 0 !important;
    vertical-align: top !important;
  }
  */
  /* Tablas - asegurar que no se desborden pero respetar layout */
  table {
    max-width: 100% !important;
    width: 100% !important;
    border-collapse: collapse !important;
  }
  /* TD con width - solo asegurar overflow visible, NO modificar width */
  td[style*='width'] {
    overflow: visible !important;
    /* NO modificar min-width ni width - respetar valores del HTML original */
  }
  /* Body y HTML - asegurar renderizado correcto */
  body, html {
    overflow: hidden !important;
    width: 100% !important;
    box-sizing: border-box !important;
  }
  /* Box-sizing para todos los elementos - necesario para wkhtmltopdf */
  * {
    box-sizing: border-box !important;
  }
  /* Div, section, article - solo límite máximo, NO forzar overflow */
  div, section, article {
    max-width: 100% !important;
    /* NO forzar overflow - respetar valores del HTML original */
  }
  /* Controlar tablas que contienen firmas - MÍNIMAS modificaciones */
  /* Solo límites máximos muy amplios - NO forzar nada más */
  table td img[src*='firma'],
  table td img[src*='firmas'],
  table td img[src*='firmaatlantida'] {
    /* Solo límites máximos muy amplios - NO forzar object-fit ni otros estilos */
    max-height: 100px !important;
    max-width: 300px !important;
  }
</style>";
        
        for (int i = 0; i < plantillas.Count; i++)
        {
            var plantilla = plantillas[i];
            
            // Primero ajustar estilos inline de imágenes para respetar límites
            var plantillaAjustada = AjustarEstilosInlineImagenes(plantilla);
            
            // Luego inyectar CSS en cada plantilla si tiene estructura HTML completa
            // Si tiene <head>, inyectar dentro del <head>
            // Si no tiene <head>, agregar al inicio del contenido
            var plantillaConCss = InyectarCssEnPlantilla(plantillaAjustada, cssImagenes);
            
            // Agregar la plantilla con CSS y estilos ajustados
            sb.AppendLine(plantillaConCss);
            
            // Agregar page-break después de cada plantilla (excepto la última)
            if (i < plantillas.Count - 1)
            {
                sb.AppendLine("<div style='page-break-after: always;'></div>");
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Inyecta CSS en la plantilla HTML, ya sea en el &lt;head&gt; o al inicio del contenido
    /// </summary>
    private string InyectarCssEnPlantilla(string plantilla, string css)
    {
        // Si la plantilla tiene estructura HTML completa con <head>
        if (plantilla.Contains("<head>", StringComparison.OrdinalIgnoreCase))
        {
            // Inyectar CSS dentro del <head>
            return plantilla.Replace(
                "<head>",
                $"<head>{css}",
                StringComparison.OrdinalIgnoreCase);
        }
        // Si tiene <html> pero no <head>, agregar <head> con CSS
        else if (plantilla.Contains("<html>", StringComparison.OrdinalIgnoreCase))
        {
            return plantilla.Replace(
                "<html>",
                $"<html><head>{css}</head>",
                StringComparison.OrdinalIgnoreCase);
        }
        // Si es un fragmento HTML, agregar CSS al inicio
        else
        {
            return css + "\n" + plantilla;
        }
    }

    /// <summary>
    /// Ajusta los atributos width/height y estilos inline de las imágenes para que respeten los límites máximos
    /// También ajusta contenedores (TD, DIV) que puedan estar limitando el espacio de las imágenes
    /// Esto asegura que incluso si el HTML tiene width="75%" o height="auto" como atributos, se respeten los límites
    /// </summary>
    private string AjustarEstilosInlineImagenes(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        // Usar regex para encontrar todas las etiquetas <img> (incluyendo multilínea)
        // Patrón mejorado para capturar correctamente incluso con saltos de línea
        var imgPattern = @"<img\s+([^>]*?)>";
        var regex = new System.Text.RegularExpressions.Regex(imgPattern, 
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | 
            System.Text.RegularExpressions.RegexOptions.Singleline);

        var resultado = regex.Replace(html, match =>
        {
            var atributos = match.Groups[1].Value;
            
            // Verificar si es una imagen de firma de Atlántida (NO incluir firma del cliente)
            // Solo aplicar restricciones a la firma de Atlántida, la firma del cliente debe mantener su tamaño original
            var esFirmaAtlantida = atributos.Contains("src", StringComparison.OrdinalIgnoreCase) &&
                                  (atributos.Contains("firmaatlantida", StringComparison.OrdinalIgnoreCase) ||
                                   atributos.Contains("FirmaAtlantida", StringComparison.OrdinalIgnoreCase) ||
                                   (atributos.Contains("firma", StringComparison.OrdinalIgnoreCase) && 
                                    !atributos.Contains("cliente", StringComparison.OrdinalIgnoreCase)));

            // Límites según el tipo de imagen - RESPETAR HTML ORIGINAL AL MÁXIMO
            // Para firma de Atlántida: límites muy amplios para no interferir con width="75%" del HTML
            // Para otras imágenes (incluyendo firma del cliente): mantener tamaño original con límites razonables
            var maxHeight = esFirmaAtlantida ? "100px" : "200px";
            var maxWidth = esFirmaAtlantida ? "300px" : "100%";
            // NO usar altura fija - respetar HTML original

            // Extraer valores de width y height para preservarlos en el estilo CSS
            string? widthOriginal = null;
            string? heightOriginal = null;
            
            var widthMatch = System.Text.RegularExpressions.Regex.Match(
                atributos,
                @"\bwidth\s*=\s*[""']([^""']*)[""']",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!widthMatch.Success)
            {
                widthMatch = System.Text.RegularExpressions.Regex.Match(
                    atributos,
                    @"\bwidth\s*=\s*([^\s>""']+)",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }
            if (widthMatch.Success)
            {
                widthOriginal = widthMatch.Groups[1].Value;
            }
            
            var heightMatch = System.Text.RegularExpressions.Regex.Match(
                atributos,
                @"\bheight\s*=\s*[""']([^""']*)[""']",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!heightMatch.Success)
            {
                heightMatch = System.Text.RegularExpressions.Regex.Match(
                    atributos,
                    @"\bheight\s*=\s*([^\s>""']+)",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }
            if (heightMatch.Success)
            {
                heightOriginal = heightMatch.Groups[1].Value;
            }

            // Remover width y height como atributos HTML (los convertiremos a CSS)
            atributos = System.Text.RegularExpressions.Regex.Replace(
                atributos,
                @"\bwidth\s*=\s*[""'][^""']*[""']",
                "",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            
            atributos = System.Text.RegularExpressions.Regex.Replace(
                atributos,
                @"\bheight\s*=\s*[""'][^""']*[""']",
                "",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            atributos = System.Text.RegularExpressions.Regex.Replace(
                atributos,
                @"\bwidth\s*=\s*[^\s>""']+",
                "",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            
            atributos = System.Text.RegularExpressions.Regex.Replace(
                atributos,
                @"\bheight\s*=\s*[^\s>""']+",
                "",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            // Limpiar espacios múltiples
            atributos = System.Text.RegularExpressions.Regex.Replace(atributos, @"\s+", " ").Trim();

            // Construir el estilo CSS respetando los tamaños originales pero con límites máximos
            var estilosList = new List<string>();
            
            // Detectar si es cualquier tipo de firma (Atlántida o cliente)
            var esFirma = esFirmaAtlantida || 
                         atributos.Contains("firma", StringComparison.OrdinalIgnoreCase) ||
                         atributos.Contains("cliente", StringComparison.OrdinalIgnoreCase);
            
            // Para firma de Atlántida: RESPETAR width="75%" original, solo agregar límites máximos
            if (esFirmaAtlantida)
            {
                // Si tiene width original (ej: "75%"), preservarlo
                if (!string.IsNullOrEmpty(widthOriginal))
                {
                    // Preservar el width original (ej: "75%")
                    atributos = $"{atributos} width=\"{widthOriginal}\"";
                    estilosList.Add($"width: {widthOriginal}");
                }
                else
                {
                    // Solo si no tiene width, usar el límite máximo
                    atributos = $"{atributos} width=\"{maxWidth}\"";
                    estilosList.Add($"max-width: {maxWidth}");
                }
                
                // Agregar SOLO límites máximos muy amplios - NO forzar otros estilos
                estilosList.Add($"max-height: {maxHeight}");
                estilosList.Add($"max-width: {maxWidth}");
                // NO agregar object-fit, display, margin, padding - respetar HTML original completamente
            }
            else if (esFirma)
            {
                // Para otras firmas (cliente): eliminar espacios pero mantener tamaño original
                estilosList.Add("margin: 0 !important");
                estilosList.Add("padding: 0 !important");
                estilosList.Add("vertical-align: top !important");
                if (!string.IsNullOrEmpty(widthOriginal))
                {
                    estilosList.Add($"width: {widthOriginal}");
                }
                else
                {
                    estilosList.Add("width: auto");
                }
                if (!string.IsNullOrEmpty(heightOriginal))
                {
                    estilosList.Add($"height: {heightOriginal}");
                }
                else
                {
                    estilosList.Add("height: auto");
                }
                estilosList.Add($"max-height: {maxHeight}");
                estilosList.Add($"max-width: {maxWidth}");
                estilosList.Add("object-fit: contain");
            }
            else
            {
                // Para otras imágenes: preservar tamaños originales con límites
                if (!string.IsNullOrEmpty(widthOriginal))
                {
                    estilosList.Add($"width: {widthOriginal}");
                }
                else
                {
                    estilosList.Add("width: auto");
                }
                
                if (!string.IsNullOrEmpty(heightOriginal))
                {
                    estilosList.Add($"height: {heightOriginal}");
                }
                else
                {
                    estilosList.Add("height: auto");
                }
                
                // Agregar límites máximos para evitar desbordamiento
                estilosList.Add($"max-height: {maxHeight}");
                estilosList.Add($"max-width: {maxWidth}");
                estilosList.Add("object-fit: contain");
            }

            string estiloFinal;
            
            // Procesar style inline si existe y combinarlo
            if (atributos.Contains("style=", StringComparison.OrdinalIgnoreCase))
            {
                var styleMatch = System.Text.RegularExpressions.Regex.Match(
                    atributos,
                    @"style\s*=\s*[""']([^""']*)[""']",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (styleMatch.Success)
                {
                    var estiloActual = styleMatch.Groups[1].Value;
                    
                    // Agregar los estilos preservados al estilo existente
                    foreach (var estilo in estilosList)
                    {
                        var partes = estilo.Split(':');
                        if (partes.Length == 2)
                        {
                            estiloActual = AgregarOReemplazarEstilo(estiloActual, partes[0].Trim(), partes[1].Trim());
                        }
                    }

                    estiloFinal = estiloActual;

                    // Reemplazar el estilo en los atributos
                    atributos = atributos.Replace(
                        styleMatch.Value,
                        $"style=\"{estiloFinal}\"",
                        StringComparison.OrdinalIgnoreCase);
                }
                else
                {
                    // Si tiene style= pero no se pudo extraer, agregar los estilos nuevos
                    estiloFinal = string.Join("; ", estilosList) + ";";
                    atributos = $"{atributos} style=\"{estiloFinal}\"";
                }
            }
            else
            {
                // Si no tiene style, agregarlo con los estilos preservados y límites
                estiloFinal = string.Join("; ", estilosList) + ";";
                atributos = $"{atributos} style=\"{estiloFinal}\"";
            }

            var resultadoImg = $"<img {atributos}>";
            
            // Log para debugging (solo para firma de Atlántida)
            if (esFirmaAtlantida)
            {
                _logger.LogDebug(
                    "Imagen de firma (atlantida) procesada. Atributos originales removidos, estilo aplicado: max-height={MaxHeight}, max-width={MaxWidth}. HTML resultante: {HtmlResultante}",
                    maxHeight, maxWidth, resultadoImg);
            }
            
            return resultadoImg;
        });
        
        // También ajustar contenedores TD que puedan estar limitando las imágenes de firma
        resultado = AjustarContenedoresImagenes(resultado);
        
        // Ajustar espaciado de líneas horizontales (hr) que son las líneas de firma
        resultado = AjustarLineasFirma(resultado);
        
        // Reducir espaciado en filas de tabla que contienen firmas y líneas
        resultado = ReducirEspaciadoFilasFirma(resultado);
        
        // Procesar elementos antes y después de líneas hr para eliminar espacios
        resultado = EliminarEspaciosAlrededorLineas(resultado);
        
        return resultado;
    }

    /// <summary>
    /// Ajusta los contenedores (TD, DIV) que contienen imágenes de firma para evitar limitaciones de espacio
    /// </summary>
    private string AjustarContenedoresImagenes(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        // Buscar TD que contengan imágenes de firma (Atlántida o cliente) y ajustar sus estilos
        // Patrón mejorado para capturar TD con imágenes de firma incluso con saltos de línea y contenido complejo
        var tdPattern = @"<td\s+([^>]*?)>((?:[^<]|<(?!\/td>))*?<img[^>]*?src\s*=\s*[""'][^""']*(?:firma|Firma)[^""']*[""'][^>]*>(?:[^<]|<(?!\/td>))*?)<\/td>";
        var regexTd = new System.Text.RegularExpressions.Regex(tdPattern, 
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | 
            System.Text.RegularExpressions.RegexOptions.Singleline);

        return regexTd.Replace(html, match =>
        {
            var atributosTd = match.Groups[1].Value;
            var contenidoTd = match.Groups[2].Value;

            // Si el TD tiene width muy pequeño (ej: width: 25px), ajustarlo para permitir más espacio
            if (atributosTd.Contains("width", StringComparison.OrdinalIgnoreCase))
            {
                // Verificar si tiene width muy pequeño
                var widthMatch = System.Text.RegularExpressions.Regex.Match(
                    atributosTd,
                    @"width\s*:\s*(\d+)px",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (widthMatch.Success && int.TryParse(widthMatch.Groups[1].Value, out var widthValue) && widthValue < 100)
                {
                    // Remover width restrictivo y agregar min-width y overflow
                    atributosTd = System.Text.RegularExpressions.Regex.Replace(
                        atributosTd,
                        @"width\s*:\s*\d+px",
                        "",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                    // Agregar estilos para permitir más espacio
                    if (atributosTd.Contains("style=", StringComparison.OrdinalIgnoreCase))
                    {
                        var styleMatch = System.Text.RegularExpressions.Regex.Match(
                            atributosTd,
                            @"style\s*=\s*[""']([^""']*)[""']",
                            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                        if (styleMatch.Success)
                        {
                            var estiloActual = styleMatch.Groups[1].Value;
                            estiloActual = AgregarOReemplazarEstilo(estiloActual, "overflow", "visible");
                            estiloActual = AgregarOReemplazarEstilo(estiloActual, "min-width", "auto");
                            estiloActual = AgregarOReemplazarEstilo(estiloActual, "width", "auto");

                            atributosTd = atributosTd.Replace(
                                styleMatch.Value,
                                $"style=\"{estiloActual}\"",
                                StringComparison.OrdinalIgnoreCase);
                        }
                    }
                    else
                    {
                        atributosTd = $"{atributosTd} style=\"overflow: visible; min-width: auto; width: auto;\"";
                    }
                }
            }
            else
            {
                // Si no tiene width, asegurar que tenga overflow visible y ajustar margins negativos
                if (atributosTd.Contains("style=", StringComparison.OrdinalIgnoreCase))
                {
                    var styleMatch = System.Text.RegularExpressions.Regex.Match(
                        atributosTd,
                        @"style\s*=\s*[""']([^""']*)[""']",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                    if (styleMatch.Success)
                    {
                        var estiloActual = styleMatch.Groups[1].Value.Trim();
                        // Limpiar dobles espacios y puntos y comas duplicados
                        estiloActual = System.Text.RegularExpressions.Regex.Replace(estiloActual, @"\s*;\s*;+", "; ");
                        estiloActual = estiloActual.Trim().TrimEnd(';').Trim();
                        
                        // Agregar overflow visible y reducir line-height/font-size para minimizar espacio vertical
                        if (!estiloActual.Contains("overflow", StringComparison.OrdinalIgnoreCase))
                        {
                            estiloActual = AgregarOReemplazarEstilo(estiloActual, "overflow", "visible");
                        }
                        // Reducir line-height para minimizar espacio vertical (ayuda a que márgenes negativos funcionen)
                        if (!estiloActual.Contains("line-height", StringComparison.OrdinalIgnoreCase))
                        {
                            estiloActual = AgregarOReemplazarEstilo(estiloActual, "line-height", "0.8");
                        }
                        // Reducir font-size para minimizar espacio vertical adicional
                        if (!estiloActual.Contains("font-size", StringComparison.OrdinalIgnoreCase))
                        {
                            estiloActual = AgregarOReemplazarEstilo(estiloActual, "font-size", "0");
                        }

                        atributosTd = atributosTd.Replace(
                            styleMatch.Value,
                            $"style=\"{estiloActual}\"",
                            StringComparison.OrdinalIgnoreCase);
                    }
                }
                else
                {
                    // Solo agregar overflow: visible, respetar el resto del HTML original
                    atributosTd = $"{atributosTd} style=\"overflow: visible;\"";
                }
            }

            var resultadoTd = $"<td {atributosTd}>{contenidoTd}</td>";
            
            // Log para debugging (solo para TD con firmas, incluyendo cliente)
            if (contenidoTd.Contains("firma", StringComparison.OrdinalIgnoreCase) || 
                contenidoTd.Contains("cliente", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug(
                    "TD con imagen de firma procesado. Atributos TD: {AtributosTd}",
                    atributosTd);
            }
            
            return resultadoTd;
        });
    }

    /// <summary>
    /// Ajusta el espaciado de las líneas horizontales (hr) que son las líneas de firma
    /// Reduce el espacio antes y después de las líneas para que estén más cerca de las firmas
    /// </summary>
    private string AjustarLineasFirma(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        // Buscar todas las etiquetas <hr> (líneas horizontales) y ajustar sus márgenes
        var hrPattern = @"<hr\s*([^>]*?)>";
        var regexHr = new System.Text.RegularExpressions.Regex(hrPattern, 
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | 
            System.Text.RegularExpressions.RegexOptions.Singleline);

        return regexHr.Replace(html, match =>
        {
            var atributosHr = match.Groups[1].Value;

            // Si tiene style, ajustar márgenes
            if (atributosHr.Contains("style=", StringComparison.OrdinalIgnoreCase))
            {
                var styleMatch = System.Text.RegularExpressions.Regex.Match(
                    atributosHr,
                    @"style\s*=\s*[""']([^""']*)[""']",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (styleMatch.Success)
                {
                    var estiloActual = styleMatch.Groups[1].Value.Trim();
                    estiloActual = System.Text.RegularExpressions.Regex.Replace(estiloActual, @"\s*;\s*;+", "; ");
                    estiloActual = estiloActual.Trim().TrimEnd(';').Trim();
                    
                    // NORMALIZAR estilos para que todas las líneas hr se vean iguales
                    estiloActual = AgregarOReemplazarEstilo(estiloActual, "border", "none");
                    estiloActual = AgregarOReemplazarEstilo(estiloActual, "border-top", "1px solid #000");
                    estiloActual = AgregarOReemplazarEstilo(estiloActual, "height", "1px");
                    estiloActual = AgregarOReemplazarEstilo(estiloActual, "margin", "0");
                    estiloActual = AgregarOReemplazarEstilo(estiloActual, "padding", "0");
                    estiloActual = AgregarOReemplazarEstilo(estiloActual, "line-height", "0");

                    atributosHr = atributosHr.Replace(
                        styleMatch.Value,
                        $"style=\"{estiloActual}\"",
                        StringComparison.OrdinalIgnoreCase);
                }
            }
            else
            {
                // Si no tiene style, agregar estilos normalizados para que todas las líneas se vean iguales
                atributosHr = $"{atributosHr} style=\"border: none; border-top: 1px solid #000; height: 1px; margin: 0; padding: 0; line-height: 0;\"";
            }

            return $"<hr {atributosHr}>";
        });
    }

    /// <summary>
    /// Reduce el espaciado en filas de tabla (TR) que contienen firmas y líneas de firma
    /// Esto asegura que las firmas, líneas y texto estén más cerca entre sí
    /// </summary>
    private string ReducirEspaciadoFilasFirma(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        // Buscar filas de tabla que contengan firmas o líneas de firma
        // Patrón para capturar TR completo con su contenido
        var trPattern = @"<tr\s+([^>]*?)>((?:[^<]|<(?!\/tr>))*?)<\/tr>";
        var regexTr = new System.Text.RegularExpressions.Regex(trPattern, 
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | 
            System.Text.RegularExpressions.RegexOptions.Singleline);

        return regexTr.Replace(html, match =>
        {
            var atributosTr = match.Groups[1].Value;
            var contenidoTr = match.Groups[2].Value;

            // Verificar si esta fila contiene firmas o líneas de firma
            var contieneFirma = contenidoTr.Contains("firma", StringComparison.OrdinalIgnoreCase) ||
                                contenidoTr.Contains("Firma", StringComparison.OrdinalIgnoreCase) ||
                                contenidoTr.Contains("cliente", StringComparison.OrdinalIgnoreCase) ||
                                contenidoTr.Contains("Cliente", StringComparison.OrdinalIgnoreCase) ||
                                contenidoTr.Contains("<hr", StringComparison.OrdinalIgnoreCase) ||
                                contenidoTr.Contains("Seguros Atlántida", StringComparison.OrdinalIgnoreCase) ||
                                contenidoTr.Contains("Asegurado", StringComparison.OrdinalIgnoreCase);

            if (!contieneFirma)
                return match.Value; // No modificar filas que no contengan firmas

            // Ajustar estilos de la fila para reducir espaciado
            if (atributosTr.Contains("style=", StringComparison.OrdinalIgnoreCase))
            {
                var styleMatch = System.Text.RegularExpressions.Regex.Match(
                    atributosTr,
                    @"style\s*=\s*[""']([^""']*)[""']",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (styleMatch.Success)
                {
                    var estiloActual = styleMatch.Groups[1].Value.Trim();
                    estiloActual = System.Text.RegularExpressions.Regex.Replace(estiloActual, @"\s*;\s*;+", "; ");
                    estiloActual = estiloActual.Trim().TrimEnd(';').Trim();
                    
                    // RESPETAR HTML ORIGINAL: Solo asegurar overflow visible, NO modificar márgenes/padding
                    if (!estiloActual.Contains("overflow", StringComparison.OrdinalIgnoreCase))
                    {
                        estiloActual = AgregarOReemplazarEstilo(estiloActual, "overflow", "visible");
                    }
                    // NO modificar margin-top, margin-bottom, padding-top, padding-bottom - preservar valores originales

                    atributosTr = atributosTr.Replace(
                        styleMatch.Value,
                        $"style=\"{estiloActual}\"",
                        StringComparison.OrdinalIgnoreCase);
                }
            }
            else
            {
                // Si no tiene style, solo agregar overflow visible
                atributosTr = $"{atributosTr} style=\"overflow: visible;\"";
            }

            // También procesar los TD dentro de esta fila para reducir espaciado
            contenidoTr = System.Text.RegularExpressions.Regex.Replace(contenidoTr,
                @"<td\s+([^>]*?)>",
                tdMatch =>
                {
                    var atributosTd = tdMatch.Groups[1].Value;
                    if (atributosTd.Contains("style=", StringComparison.OrdinalIgnoreCase))
                    {
                        var styleMatchTd = System.Text.RegularExpressions.Regex.Match(
                            atributosTd,
                            @"style\s*=\s*[""']([^""']*)[""']",
                            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                        if (styleMatchTd.Success)
                        {
                            var estiloTd = styleMatchTd.Groups[1].Value.Trim();
                            estiloTd = System.Text.RegularExpressions.Regex.Replace(estiloTd, @"\s*;\s*;+", "; ");
                            estiloTd = estiloTd.Trim().TrimEnd(';').Trim();
                            
                            // RESPETAR HTML ORIGINAL: Solo asegurar overflow visible
                            if (!estiloTd.Contains("overflow", StringComparison.OrdinalIgnoreCase))
                            {
                                estiloTd = AgregarOReemplazarEstilo(estiloTd, "overflow", "visible");
                            }
                            // NO modificar margin-top, margin-bottom, padding-top, padding-bottom - preservar valores originales

                            atributosTd = atributosTd.Replace(
                                styleMatchTd.Value,
                                $"style=\"{estiloTd}\"",
                                StringComparison.OrdinalIgnoreCase);
                        }
                    }
                else
                {
                    // Agregar overflow visible y reducir line-height/font-size para minimizar espacio vertical
                    atributosTd = $"{atributosTd} style=\"overflow: visible; line-height: 0.8; font-size: 0;\"";
                }
                    return $"<td {atributosTd}>";
                },
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | 
                System.Text.RegularExpressions.RegexOptions.Singleline);

            return $"<tr {atributosTr}>{contenidoTr}</tr>";
        });
    }

    /// <summary>
    /// Elimina espacios alrededor de las líneas hr (antes y después) procesando elementos adyacentes
    /// </summary>
    private string EliminarEspaciosAlrededorLineas(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        // Buscar elementos que están antes de hr (como imágenes de firma) y reducir su margin-bottom
        // Patrón: cualquier elemento seguido de hr
        var antesHrPattern = @"(<(?:img|td|div|p|span)[^>]*?>)\s*(<hr[^>]*?>)";
        var regexAntesHr = new System.Text.RegularExpressions.Regex(antesHrPattern, 
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | 
            System.Text.RegularExpressions.RegexOptions.Singleline);

        html = regexAntesHr.Replace(html, match =>
        {
            var elementoAntes = match.Groups[1].Value;
            var hr = match.Groups[2].Value;
            
            // Si el elemento antes tiene style, reducir margin-bottom
            if (elementoAntes.Contains("style=", StringComparison.OrdinalIgnoreCase))
            {
                var styleMatch = System.Text.RegularExpressions.Regex.Match(
                    elementoAntes,
                    @"style\s*=\s*[""']([^""']*)[""']",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (styleMatch.Success)
                {
                    var estiloActual = styleMatch.Groups[1].Value.Trim();
                    // RESPETAR HTML ORIGINAL: NO modificar margin-bottom ni padding-bottom
                    // Preservar márgenes negativos originales (ej: margin: 1pt 0pt -20pt 0pt)
                    // No hacer cambios aquí
                    
                    elementoAntes = elementoAntes.Replace(
                        styleMatch.Value,
                        $"style=\"{estiloActual}\"",
                        StringComparison.OrdinalIgnoreCase);
                }
            }
            // Si no tiene style, no agregar nada - respetar HTML original
            
            return $"{elementoAntes}{hr}";
        });

        // Buscar elementos que están después de hr y reducir su margin-top
        var despuesHrPattern = @"(<hr[^>]*?>)\s*(<(?:td|div|p|span)[^>]*?>)";
        var regexDespuesHr = new System.Text.RegularExpressions.Regex(despuesHrPattern, 
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | 
            System.Text.RegularExpressions.RegexOptions.Singleline);

        html = regexDespuesHr.Replace(html, match =>
        {
            var hr = match.Groups[1].Value;
            var elementoDespues = match.Groups[2].Value;
            
            // Si el elemento después tiene style, reducir margin-top
            if (elementoDespues.Contains("style=", StringComparison.OrdinalIgnoreCase))
            {
                var styleMatch = System.Text.RegularExpressions.Regex.Match(
                    elementoDespues,
                    @"style\s*=\s*[""']([^""']*)[""']",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (styleMatch.Success)
                {
                    var estiloActual = styleMatch.Groups[1].Value.Trim();
                    // RESPETAR HTML ORIGINAL: NO modificar margin-top ni padding-top
                    // Preservar valores originales del HTML
                    // No hacer cambios aquí
                    
                    elementoDespues = elementoDespues.Replace(
                        styleMatch.Value,
                        $"style=\"{estiloActual}\"",
                        StringComparison.OrdinalIgnoreCase);
                }
            }
            // Si no tiene style, no agregar nada - respetar HTML original
            
            return $"{hr}{elementoDespues}";
        });

        return html;
    }

    /// <summary>
    /// Agrega o reemplaza un estilo CSS en una cadena de estilos
    /// </summary>
    private string AgregarOReemplazarEstilo(string estilos, string propiedad, string valor)
    {
        var propiedadLower = propiedad.ToLowerInvariant();
        var regex = new System.Text.RegularExpressions.Regex(
            $@"{propiedadLower}\s*:\s*[^;]+",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        if (regex.IsMatch(estilos))
        {
            // Reemplazar el estilo existente
            return regex.Replace(estilos, $"{propiedadLower}: {valor}");
        }
        else
        {
            // Agregar el nuevo estilo
            return string.IsNullOrWhiteSpace(estilos)
                ? $"{propiedadLower}: {valor}"
                : $"{estilos}; {propiedadLower}: {valor}";
        }
    }

    /// <summary>
    /// Obtiene el tamaño de papel según la configuración
    /// </summary>
    private PaperKind ObtenerTamanoPapel(string tamanoPapel)
    {
        return tamanoPapel?.ToUpperInvariant() switch
        {
            "A4" => PaperKind.A4,
            "LETTER" => PaperKind.Letter,
            "LEGAL" => PaperKind.Legal,
            "A3" => PaperKind.A3,
            "A5" => PaperKind.A5,
            _ => PaperKind.A4
        };
    }

    /// <summary>
    /// Prepara el texto del header reemplazando placeholders de páginas
    /// wkhtmltopdf usa [page] y [toPage] con corchetes para páginas dinámicas
    /// Convierte {page} y {toPage} (llaves) a [page] y [toPage] (corchetes) para compatibilidad
    /// </summary>
    private string PrepararTextoHeader(string? textoHeader)
    {
        if (string.IsNullOrEmpty(textoHeader))
            return "Página [page] de [toPage]";

        // wkhtmltopdf requiere [page] y [toPage] con corchetes para páginas dinámicas
        // Convertir {page} y {toPage} (llaves) a [page] y [toPage] (corchetes)
        return textoHeader
            .Replace("{page}", "[page]", StringComparison.OrdinalIgnoreCase)
            .Replace("{toPage}", "[toPage]", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Prepara el texto del footer reemplazando [date] con la fecha del certificado formateada
    /// wkhtmltopdf usa [date] con corchetes, pero lo reemplazamos manualmente con la fecha del certificado
    /// </summary>
    private string PrepararTextoFooter(string? textoFooter, DateTime fechaCertificado)
    {
        if (string.IsNullOrEmpty(textoFooter))
            return fechaCertificado.ToString("dd/MM/yyyy");

        // Formatear fecha del certificado (formato estándar: dd/MM/yyyy)
        var fechaFormateada = fechaCertificado.ToString("dd/MM/yyyy");

        // Reemplazar [date] con la fecha del certificado
        // También soportar {date} para compatibilidad
        return textoFooter
            .Replace("[date]", fechaFormateada, StringComparison.OrdinalIgnoreCase)
            .Replace("{date}", fechaFormateada, StringComparison.OrdinalIgnoreCase);
    }
}

