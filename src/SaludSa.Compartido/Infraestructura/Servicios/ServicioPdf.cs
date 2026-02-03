using Microsoft.Extensions.Options;
using PuppeteerSharp;
using PuppeteerSharp.Media;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Infraestructura.Servicios;

/// <summary>
/// Servicio para convertir HTML a PDF usando PuppeteerSharp (Chromium moderno)
/// Soporta CSS moderno completo incluyendo flexbox, grid y porcentajes
/// </summary>
public class ServicioPdf : IServicioPdf
{
    private readonly ILoggerPort _loggerEventGrid;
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
        ILoggerPort loggerEventGrid,
        IOptions<OpcionesPdf>? opcionesPdf = null)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _opcionesPorDefecto = opcionesPdf?.Value ?? new OpcionesPdf();
    }

    /// <summary>
    /// Obtiene la ruta del ejecutable de Chromium.
    /// Prioridad: 1) Configuración, 2) Variable de entorno, 3) Rutas comunes del sistema, 4) Descarga automática
    /// </summary>
    private async Task<string?> ObtenerRutaChromiumAsync(OpcionesPdf opcionesPorDefecto)
    {
        if (_browserListo && _chromiumPath != null)
            return _chromiumPath;

        await _semaphore.WaitAsync();
        try
        {
            if (_browserListo && _chromiumPath != null)
                return _chromiumPath;

            var ruta = await BuscarRutaChromiumAsync(opcionesPorDefecto);
            if (ruta != null)
                return ruta;

            throw new InvalidOperationException("No se pudo encontrar ni descargar Chrome/Chromium");
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task<string?> BuscarRutaChromiumAsync(OpcionesPdf opcionesPorDefecto)
    {
        // 1. Verificar configuración en appsettings.json
        var rutaConfig = ObtenerRutaDesdeConfiguracion(opcionesPorDefecto);
        if (rutaConfig != null)
            return rutaConfig;

        // 2. Verificar variable de entorno PUPPETEER_EXECUTABLE_PATH
        var rutaEnv = ObtenerRutaDesdeVariableEntorno();
        if (rutaEnv != null)
            return rutaEnv;

        // 3. En Linux (Azure App Service/Functions), usar BrowserFetcher con ruta específica
        if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Linux))
        {
            var rutaLinux = await ObtenerRutaDesdeLinuxAsync();
            if (rutaLinux != null)
                return rutaLinux;
        }

        // 4. Buscar en rutas comunes del sistema (Windows/macOS/Docker con Chromium instalado)
        var rutaComun = ObtenerRutaDesdeRutasComunes();
        if (rutaComun != null)
            return rutaComun;

        // 5. Usar BrowserFetcher como último recurso (Windows/macOS)
        return await ObtenerRutaDesdeBrowserFetcherFallbackAsync();
    }

    private static string? ObtenerRutaDesdeConfiguracion(OpcionesPdf opcionesPorDefecto)
    {
        if (!string.IsNullOrWhiteSpace(opcionesPorDefecto.ChromiumPath) && File.Exists(opcionesPorDefecto.ChromiumPath))
        {
            return SetBrowserPath(opcionesPorDefecto.ChromiumPath);
        }
        return null;
    }

    private static string? ObtenerRutaDesdeVariableEntorno()
    {
        var envPath = Environment.GetEnvironmentVariable("PUPPETEER_EXECUTABLE_PATH");
        if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(envPath))
        {
            SetBrowserPath(envPath);
            return _chromiumPath!;
        }
        return null;
    }

    /// <summary>
    /// Crea un directorio temporal específico de la aplicación con permisos restringidos
    /// </summary>
    private async Task<string> CrearDirectorioTemporalSeguroAsync()
    {
        var directorioTemporalAplicacion = Path.Combine(Path.GetTempPath(), "saludsa-chromium");
        
        if (!Directory.Exists(directorioTemporalAplicacion))
        {
            Directory.CreateDirectory(directorioTemporalAplicacion);
            await EstablecerPermisosRestringidosAsync(directorioTemporalAplicacion);
        }

        return directorioTemporalAplicacion;
    }

    /// <summary>
    /// Establece permisos restringidos (700) en Linux para el directorio especificado
    /// </summary>
    private async Task EstablecerPermisosRestringidosAsync(string directorio)
    {
        if (!System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Linux))
            return;

        try
        {
            var processInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "/bin/chmod",
                Arguments = $"700 \"{directorio}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            
            using var process = System.Diagnostics.Process.Start(processInfo);
            if (process == null)
                return;

            await process.WaitForExitAsync();
            
            if (process.ExitCode != 0)
            {
                var errorOutput = await process.StandardError.ReadToEndAsync();
                var mensaje = $"No se pudieron establecer permisos 700 en '{directorio}'. " +
                             $"Código de salida: {process.ExitCode}. Error: {errorOutput}";
                
                _loggerEventGrid.Warning(mensaje, new Dictionary<string, string>
                {
                    { "Directorio", directorio },
                    { "CodigoSalida", process.ExitCode.ToString() },
                    { "Error", errorOutput }
                });
            }
        }
        catch (Exception ex)
        {
            var mensaje = $"Error al establecer permisos en '{directorio}': {ex.Message}";
            _loggerEventGrid.Warning(mensaje, new Dictionary<string, string>
            {
                { "Directorio", directorio },
                { "TipoExcepcion", ex.GetType().Name },
                { "StackTrace", ex.StackTrace ?? string.Empty }
            });
        }
    }

    private async Task<string?> ObtenerRutaDesdeLinuxAsync()
    {
        var directorioTemporalAplicacion = await CrearDirectorioTemporalSeguroAsync();

        var browserFetcher = new BrowserFetcher(new BrowserFetcherOptions
        {
            Path = directorioTemporalAplicacion
        });

        var installedBrowser = browserFetcher.GetInstalledBrowsers().FirstOrDefault();
        
        if (installedBrowser == null)
        {
            await browserFetcher.DownloadAsync();
            installedBrowser = browserFetcher.GetInstalledBrowsers().FirstOrDefault();
        }

        if (installedBrowser != null)
        {
            return SetBrowserPath(installedBrowser.GetExecutablePath());
        }

        return null;
    }

    private static string? ObtenerRutaDesdeRutasComunes()
    {
        var rutaEncontrada = RutasChromiumComunes.FirstOrDefault(File.Exists);
        if (rutaEncontrada != null)
        {
            return SetBrowserPath(rutaEncontrada);
        }
        return null;
    }

    private async Task<string?> ObtenerRutaDesdeBrowserFetcherFallbackAsync()
    {
        var directorioTemporalAplicacion = await CrearDirectorioTemporalSeguroAsync();

        var browserFetcherFallback = new BrowserFetcher(new BrowserFetcherOptions
        {
            Path = directorioTemporalAplicacion
        });

        var installedBrowserFallback = browserFetcherFallback.GetInstalledBrowsers().FirstOrDefault();
        
        if (installedBrowserFallback == null)
        {
            await browserFetcherFallback.DownloadAsync();
            installedBrowserFallback = browserFetcherFallback.GetInstalledBrowsers().FirstOrDefault();
        }

        if (installedBrowserFallback != null)
        {
            SetBrowserPath(installedBrowserFallback.GetExecutablePath());
            return _chromiumPath!;
        }

        return null;
    }

    /// <summary>
    /// Establece la ruta del navegador de forma estática (para evitar issue S2696)
    /// </summary>
    private static string SetBrowserPath(string path)
    {
        _chromiumPath = path;
        _browserListo = true;
        return path;
    }

    public async Task<byte[]> ConvertirHtmlAPdfAsync(
        List<string> htmlPlantillas,
        OpcionesPdf? opciones = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener ruta de Chromium (detecta automáticamente o descarga si es necesario)
            var chromiumPath = await ObtenerRutaChromiumAsync(_opcionesPorDefecto);

            // Usar opciones personalizadas si se proporcionan, sino las del appsettings.json
            var opcionesFinales = opciones ?? _opcionesPorDefecto;

            // Preparar HTML combinado con page-break entre plantillas
            var htmlCombinado = ServicioPdf.PrepararHtmlCompleto(htmlPlantillas, opcionesFinales);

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
            // Timeout aumentado a 180 segundos (3 minutos) para dar tiempo a renderizar imágenes Base64
            // especialmente cuando hay muchas imágenes o HTML grande
            // Usar Load en lugar de Networkidle0 porque las imágenes Base64 no requieren red
            await page.SetContentAsync(htmlCombinado, new NavigationOptions
            {
                WaitUntil = new[] { WaitUntilNavigation.Load },
                Timeout = 180000
            });

            // Esperar un poco más para que las imágenes Base64 se rendericen completamente
            await Task.Delay(1000, cancellationToken);

            // Generar PDF usando configuración de appsettings.json
            var pdfBytes = await page.PdfDataAsync(new PdfOptions
            {
                Format = ServicioPdf.ObtenerTamanoPapel(opcionesFinales.TamanoPapel),
                Landscape = opcionesFinales.Orientacion?.Equals("Landscape", StringComparison.OrdinalIgnoreCase) == true,
                PrintBackground = true,
                Scale = opcionesFinales.Escala,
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

            return pdfBytes;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al convertir HTML a PDF con Chromium",
                ex,
                new Dictionary<string, string>
                {
                    { "TotalPlantillas", htmlPlantillas.Count.ToString() }
                });
            throw;
        }
    }

    /// <summary>
    /// Prepara el HTML completo SIN modificar los estilos del HTML original.
    /// Cada plantilla se envuelve en un contenedor con page-break para mantener estilos aislados.
    /// </summary>
    private static string PrepararHtmlCompleto(List<string> plantillas, OpcionesPdf opciones)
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
    private static PaperFormat ObtenerTamanoPapel(string tamanoPapel)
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
