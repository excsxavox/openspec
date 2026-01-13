using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PuppeteerSharp;
using PuppeteerSharp.Media;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Compartido.Infraestructura.Servicios;

/// <summary>
/// Servicio para convertir HTML a PDF usando PuppeteerSharp (Chromium moderno)
/// Soporta CSS moderno completo incluyendo flexbox, grid y porcentajes
/// </summary>
public class ServicioPdf : IServicioPdf
{
    private readonly ILogger<ServicioPdf> _logger;
    private readonly OpcionesPdf _opcionesPorDefecto;
    private static bool _browserListo = false;
    private static string? _chromiumPath = null;
    private static readonly SemaphoreSlim _semaphore = new(1, 1);
    
    /// <summary>
    /// Rutas comunes de Chrome/Chromium en diferentes sistemas operativos
    /// </summary>
    private static readonly string[] RutasChromiumComunes = 
    {
        // Linux (Docker/Alpine/Ubuntu)
        "/usr/bin/chromium-browser",
        "/usr/bin/chromium",
        "/usr/bin/google-chrome",
        "/usr/bin/google-chrome-stable",
        // Windows
        @"C:\Program Files\Google\Chrome\Application\chrome.exe",
        @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
        // macOS
        "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
        "/Applications/Chromium.app/Contents/MacOS/Chromium"
    };

    public ServicioPdf(
        ILogger<ServicioPdf> logger,
        IOptions<OpcionesPdf>? opcionesPdf = null)
    {
        _logger = logger;
        _opcionesPorDefecto = opcionesPdf?.Value ?? new OpcionesPdf();
    }

    /// <summary>
    /// Obtiene la ruta del ejecutable de Chromium.
    /// Prioridad: 1) Configuración, 2) Variable de entorno, 3) Rutas comunes del sistema, 4) Descarga automática
    /// </summary>
    private async Task<string?> ObtenerRutaChromiumAsync()
    {
        if (_browserListo && _chromiumPath != null)
            return _chromiumPath;

        await _semaphore.WaitAsync();
        try
        {
            if (_browserListo && _chromiumPath != null)
                return _chromiumPath;

            _logger.LogInformation("Buscando ejecutable de Chrome/Chromium...");

            // 1. Verificar configuración en appsettings.json
            if (!string.IsNullOrWhiteSpace(_opcionesPorDefecto.ChromiumPath))
            {
                if (File.Exists(_opcionesPorDefecto.ChromiumPath))
                {
                    _chromiumPath = _opcionesPorDefecto.ChromiumPath;
                    _browserListo = true;
                    _logger.LogInformation("Usando Chromium desde configuración: {Path}", _chromiumPath);
                    return _chromiumPath;
                }
                _logger.LogWarning("Ruta configurada de Chromium no existe: {Path}", _opcionesPorDefecto.ChromiumPath);
            }

            // 2. Verificar variable de entorno PUPPETEER_EXECUTABLE_PATH
            var envPath = Environment.GetEnvironmentVariable("PUPPETEER_EXECUTABLE_PATH");
            if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(envPath))
            {
                _chromiumPath = envPath;
                _browserListo = true;
                _logger.LogInformation("Usando Chromium desde variable de entorno: {Path}", _chromiumPath);
                return _chromiumPath;
            }

            // 3. En Linux (Azure App Service/Functions), usar BrowserFetcher con ruta específica
            // Este enfoque funcionó exitosamente en Azure Functions
            var isLinux = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Linux);
            
            if (isLinux)
            {
                _logger.LogInformation("Sistema Linux detectado. Usando BrowserFetcher con ruta /tmp (enfoque Azure Functions)...");
                
                // Usar el mismo enfoque que funcionó en Azure Functions
                // Especificar ruta /tmp explícitamente (compatible con Azure Functions/App Service)
                var browserFetcher = new BrowserFetcher(new BrowserFetcherOptions
                {
                    Path = "/tmp" // Ruta donde se guarda Chromium
                });

                // Verificar si ya está descargado
                var installedBrowser = browserFetcher.GetInstalledBrowsers().FirstOrDefault();
                
                if (installedBrowser == null)
                {
                    // Descargar Chromium si no existe (solo una vez)
                    // DownloadAsync() sin parámetros descarga la versión estable por defecto
                    _logger.LogInformation("No se encontró Chromium. Descargando versión estable (~300MB, solo una vez)...");
                    await browserFetcher.DownloadAsync();
                    installedBrowser = browserFetcher.GetInstalledBrowsers().FirstOrDefault();
                    _logger.LogInformation("Chromium descargado exitosamente");
                }

                if (installedBrowser != null)
                {
                    _chromiumPath = installedBrowser.GetExecutablePath();
                    _browserListo = true;
                    _logger.LogInformation("Usando Chromium de Puppeteer (descargado en /tmp): {Path}", _chromiumPath);
                    return _chromiumPath;
                }
            }

            // 4. Buscar en rutas comunes del sistema (Windows/macOS/Docker con Chromium instalado)
            foreach (var ruta in RutasChromiumComunes)
            {
                if (File.Exists(ruta))
                {
                    _chromiumPath = ruta;
                    _browserListo = true;
                    _logger.LogInformation("Chromium detectado en el sistema: {Path}", _chromiumPath);
                    return _chromiumPath;
                }
            }

            // 5. Usar BrowserFetcher como último recurso (Windows/macOS)
            // Usar el mismo enfoque que funcionó en Azure Functions
            _logger.LogInformation("Usando BrowserFetcher como último recurso (Windows/macOS)...");
            var browserFetcherFallback = new BrowserFetcher(new BrowserFetcherOptions
            {
                Path = Path.GetTempPath() // Usar directorio temporal del sistema
            });

            // Verificar si ya está descargado
            var installedBrowserFallback = browserFetcherFallback.GetInstalledBrowsers().FirstOrDefault();
            
            if (installedBrowserFallback == null)
            {
                _logger.LogInformation("No se encontró Chrome/Chromium. Descargando versión estable (~300MB, solo una vez)...");
                // DownloadAsync() sin parámetros descarga la versión estable por defecto
                await browserFetcherFallback.DownloadAsync();
                installedBrowserFallback = browserFetcherFallback.GetInstalledBrowsers().FirstOrDefault();
                _logger.LogInformation("Chromium descargado exitosamente");
            }

            if (installedBrowserFallback != null)
            {
                _chromiumPath = installedBrowserFallback.GetExecutablePath();
                _browserListo = true;
                _logger.LogInformation("Usando Chromium de Puppeteer: {Path}", _chromiumPath);
                return _chromiumPath;
            }

            throw new InvalidOperationException("No se pudo encontrar ni descargar Chrome/Chromium");
        }
        finally
        {
            _semaphore.Release();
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
                "Convirtiendo {Total} plantilla(s) HTML a PDF con Chromium",
                htmlPlantillas.Count);

            // Obtener ruta de Chromium (detecta automáticamente o descarga si es necesario)
            var chromiumPath = await ObtenerRutaChromiumAsync();

            // Usar opciones personalizadas si se proporcionan, sino las del appsettings.json
            var opcionesFinales = opciones ?? _opcionesPorDefecto;

            // Preparar HTML combinado con page-break entre plantillas
            var htmlCombinado = PrepararHtmlCompleto(htmlPlantillas, opcionesFinales);

            // Lanzar navegador headless con la ruta detectada
            var launchOptions = new LaunchOptions
            {
                Headless = true,
                Args = new[] 
                { 
                    "--no-sandbox", 
                    "--disable-setuid-sandbox",
                    "--disable-dev-shm-usage",
                    "--disable-gpu"
                }
            };
            
            // Usar ejecutable del sistema si está disponible
            if (!string.IsNullOrEmpty(chromiumPath))
            {
                launchOptions.ExecutablePath = chromiumPath;
            }

            await using var browser = await Puppeteer.LaunchAsync(launchOptions);

            await using var page = await browser.NewPageAsync();

            // Configurar viewport para que coincida con el diseño original de la plantilla
            await page.SetViewportAsync(new ViewPortOptions
            {
                Width = opcionesFinales.ViewportAncho,
                Height = opcionesFinales.ViewportAlto
            });

            // Usar CSS de impresión si está configurado
            if (opcionesFinales.PreferirCssImpresion)
            {
                await page.EmulateMediaTypeAsync(MediaType.Print);
            }

            // Cargar el HTML
            await page.SetContentAsync(htmlCombinado, new NavigationOptions
            {
                WaitUntil = new[] { WaitUntilNavigation.Networkidle0 },
                Timeout = 30000
            });

            // Esperar a que las imágenes Base64 se rendericen
            await Task.Delay(300, cancellationToken);

            // Generar PDF usando configuración de appsettings.json
            var pdfBytes = await page.PdfDataAsync(new PdfOptions
            {
                Format = ObtenerTamanoPapel(opcionesFinales.TamanoPapel),
                Landscape = opcionesFinales.Orientacion?.Equals("Landscape", StringComparison.OrdinalIgnoreCase) == true,
                PrintBackground = true,
                Scale = (decimal)opcionesFinales.Escala,
                MarginOptions = new MarginOptions
                {
                    Top = $"{opcionesFinales.MargenSuperior}mm",
                    Right = $"{opcionesFinales.MargenDerecho}mm",
                    Bottom = $"{opcionesFinales.MargenInferior}mm",
                    Left = $"{opcionesFinales.MargenIzquierdo}mm"
                },
                DisplayHeaderFooter = opcionesFinales.IncluirHeader || opcionesFinales.IncluirFooter,
                PreferCSSPageSize = false // Usar márgenes del appsettings, NO del CSS
            });

            _logger.LogInformation(
                "PDF generado exitosamente con Chromium. Tamaño: {Tamaño} bytes, Total páginas: {Paginas}",
                pdfBytes.Length,
                htmlPlantillas.Count);

            return pdfBytes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al convertir HTML a PDF con Chromium");
            throw;
        }
    }

    /// <summary>
    /// Prepara el HTML completo SIN modificar los estilos del HTML original.
    /// Cada plantilla se envuelve en un contenedor con page-break para mantener estilos aislados.
    /// </summary>
    private string PrepararHtmlCompleto(List<string> plantillas, OpcionesPdf opciones)
    {
        var sb = new System.Text.StringBuilder();
        
        // Estructura HTML mínima - SIN estilos globales que puedan afectar las plantillas
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html>");
        sb.AppendLine("<head>");
        sb.AppendLine("<meta charset=\"UTF-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
        // Ancho A4 en píxeles a 96 DPI = 794px (210mm)
        var anchoA4 = opciones.ViewportAncho > 0 ? opciones.ViewportAncho : 794;
        
        sb.AppendLine("<style>");
        sb.AppendLine("  @page { size: A4; }");
        sb.AppendLine("  html, body { margin: 0; padding: 0; font-size: 11px; }");
        sb.AppendLine("  * { box-sizing: border-box; }");
        sb.AppendLine($"  .pdf-page {{ page-break-after: always; width: {anchoA4}px; max-width: {anchoA4}px; }}");
        sb.AppendLine("  .pdf-page:last-child { page-break-after: auto; }");
        sb.AppendLine("</style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body style=\"margin: 0; padding: 0;\">");
        
        for (int i = 0; i < plantillas.Count; i++)
        {
            // Envolver cada plantilla en un contenedor de página
            sb.AppendLine("<div class=\"pdf-page\">");
            // Insertar el HTML tal cual viene del proveedor
            sb.AppendLine(plantillas[i]);
            sb.AppendLine("</div>");
        }
        
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");

        return sb.ToString();
    }

    /// <summary>
    /// Obtiene el tamaño de papel según la configuración
    /// </summary>
    private PaperFormat ObtenerTamanoPapel(string tamanoPapel)
    {
        return tamanoPapel?.ToUpperInvariant() switch
        {
            "A4" => PaperFormat.A4,
            "LETTER" => PaperFormat.Letter,
            "LEGAL" => PaperFormat.Legal,
            "A3" => PaperFormat.A3,
            "A5" => PaperFormat.A5,
            _ => PaperFormat.A4
        };
    }
}
