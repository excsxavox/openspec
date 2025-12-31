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
                            Right = opcionesFinales.TextoHeader ?? "Página [page] de [toPage]",
                            Line = true,
                            Spacing = 2.812
                        } : null,
                        FooterSettings = opcionesFinales.IncluirFooter ? new FooterSettings
                        {
                            FontSize = 9,
                            Center = opcionesFinales.TextoFooter ?? "Generado el [date]",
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
    /// </summary>
    private string PrepararHtmlConPageBreaks(List<string> plantillas)
    {
        var sb = new System.Text.StringBuilder();
        
        for (int i = 0; i < plantillas.Count; i++)
        {
            var plantilla = plantillas[i];
            
            // Agregar la plantilla
            sb.AppendLine(plantilla);
            
            // Agregar page-break después de cada plantilla (excepto la última)
            if (i < plantillas.Count - 1)
            {
                sb.AppendLine("<div style='page-break-after: always;'></div>");
            }
        }

        return sb.ToString();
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
}

