using System.Net;
using System.Text.RegularExpressions;
using Azure.Storage.Blobs;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using ClavesLogging = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using ClavesJson = SaludSa.Ventas.Infraestructura.Constantes.ClavesJson;
using AffinityConstantes = SaludSa.Ventas.Infraestructura.Constantes.AffinityConstantes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de imágenes.
/// Maneja la descarga desde Blob Storage y URLs externas.
/// </summary>
public class ServicioImagenes : IServicioImagenes
{
    private const string NombreSecretoConnectionString = "AzureStorage--ConnectionString";
    
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly string _urlBaseCdn;
    private readonly string _urlMarcaAgua;

    public ServicioImagenes(
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        ILoggerPort loggerEventGrid,
        IHostEnvironment environment)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        
        // Obtener CDN BaseUrl desde Key Vault usando dos niveles:
        // 1. Leer "CDNBaseUrlSecret" desde variable de entorno o appsettings.Development.json (contiene el nombre del secreto real)
        // 2. Leer ese segundo secreto que contiene la URL real
        const string nombreSecretoConfiguracion = "CDNBaseUrlSecret";
        
        // Prioridad: 1) Variable de entorno, 2) KeyVault:CDNBaseUrlSecret en appsettings.Development.json (solo desarrollo)
        var nombreSecretoReal = Environment.GetEnvironmentVariable(nombreSecretoConfiguracion);
        
        if (string.IsNullOrEmpty(nombreSecretoReal) && environment.IsDevelopment())
        {
            nombreSecretoReal = configuration["KeyVault:CDNBaseUrlSecret"];
        }

        if (string.IsNullOrEmpty(nombreSecretoReal))
        {
            throw new InvalidOperationException(
                environment.IsDevelopment()
                    ? $"No se encontró '{nombreSecretoConfiguracion}' en variable de entorno ni en KeyVault:CDNBaseUrlSecret de appsettings.Development.json"
                    : $"No se encontró '{nombreSecretoConfiguracion}' en variable de entorno");
        }

        var cdnBaseUrl = servicioKeyVault.ObtenerSecretoAsync(nombreSecretoReal)
            .GetAwaiter()
            .GetResult();

        if (string.IsNullOrEmpty(cdnBaseUrl))
        {
            throw new InvalidOperationException(
                $"No se encontró el secreto '{nombreSecretoReal}' en Key Vault o está vacío");
        }

        _urlBaseCdn = cdnBaseUrl;
        _urlMarcaAgua = configuration["BlobStorage:UrlMarcaAgua"] ?? string.Empty;
    }

    public string ObtenerUrlBaseCdn() => _urlBaseCdn;

    public string ObtenerUrlMarcaAgua() => _urlMarcaAgua;

    public async Task<string> DescargarImagenComoBase64Async(
        string urlImagen, 
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(urlImagen))
        {
            _loggerEventGrid.Warning(
                "URL de imagen vacía o nula",
                new Dictionary<string, string>());
            return string.Empty;
        }

        // Si ya es Base64, retornar tal cual
        if (urlImagen.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return urlImagen;
        }

        // Si es URL de Blob Storage, usar método específico
        if (urlImagen.Contains("blob.core.windows.net", StringComparison.OrdinalIgnoreCase))
        {
            _loggerEventGrid.Info(
                "Detectada URL de Blob Storage, usando SDK directo de Azure",
                new Dictionary<string, string>
                {
                    { "Url", urlImagen }
                });
            
            try
            {
                // Timeout más largo (30 segundos) para descargas grandes de blob storage
                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);
                
                return await DescargarDesdeBlobStorageAsync(urlImagen, linkedCts.Token);
            }
            catch (OperationCanceledException)
            {
                _loggerEventGrid.Warning(
                    "Timeout al descargar imagen desde Blob Storage, se mantendrá la URL original",
                    new Dictionary<string, string>
                    {
                        { "Url", urlImagen }
                    });
                return string.Empty; // Retornar vacío para que se mantenga la URL original
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al descargar imagen desde Blob Storage, se mantendrá la URL original",
                    ex,
                    new Dictionary<string, string>
                    {
                        { "Url", urlImagen },
                        { ClavesLogging.Error, ex.Message }
                    });
                return string.Empty; // Retornar vacío para que se mantenga la URL original
            }
        }

        // Para otras URLs, usar método genérico
        _loggerEventGrid.Info(
            "Descargando imagen desde URL externa",
            new Dictionary<string, string>
            {
                { "Url", urlImagen }
            });
        return await DescargarDesdeUrlAsync(urlImagen, cancellationToken);
    }

    public async Task<string> ProcesarImagenesEnHtmlAsync(
        string html, 
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(html))
        {
            return html;
        }

        var baseUrl = ObtenerUrlBaseConSlash();

        var htmlProcesado = html;

        // Procesar etiquetas <img> - procesa URLs completas incluso sin baseUrl
        htmlProcesado = await ProcesarEtiquetasImgAsync(htmlProcesado, baseUrl, cancellationToken);

        // Procesar referencias CSS (background-image, url()) y convertir imágenes a Base64
        htmlProcesado = await ProcesarUrlsCssAsync(htmlProcesado, baseUrl, cancellationToken);

        return htmlProcesado;
    }

    private string ObtenerUrlBaseConSlash()
    {
        var baseUrl = _urlBaseCdn;
        if (string.IsNullOrWhiteSpace(baseUrl))
            return string.Empty;

        return baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/";
    }

    private async Task<string> ProcesarEtiquetasImgAsync(
        string html, 
        string baseUrl, 
        CancellationToken cancellationToken)
    {
        var imgPattern = @"<img\s+([^>]*?)src\s*=\s*[""']([^""']+)[""']([^>]*?)>";
        var matches = Regex.Matches(html, imgPattern, RegexOptions.IgnoreCase | RegexOptions.Multiline, TimeSpan.FromSeconds(1));

        if (matches.Count == 0)
        {
            return html;
        }

        var replacements = new List<(string Original, string Replacement)>();

        // Procesar imágenes en paralelo para mejorar el rendimiento
        var tasks = new List<Task<(string? Original, string? Replacement)>>();

        foreach (Match match in matches)
        {
            tasks.Add(ProcesarEtiquetaImgConTimeoutAsync(match, baseUrl, cancellationToken));
        }

        try
        {
            // Esperar todas las tareas con un timeout total de 50 segundos para evitar bloquear
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(50));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);
            
            var resultados = await Task.WhenAll(tasks);
            
            foreach (var (original, replacement) in resultados)
            {
                if (original != null && replacement != null)
                {
                    replacements.Add((original, replacement));
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Si hay timeout, procesar solo las imágenes que ya se descargaron
            _loggerEventGrid.Warning(
                "Timeout al procesar todas las imágenes, se usarán las que se pudieron descargar",
                new Dictionary<string, string>
                {
                    { "TotalImagenes", matches.Count.ToString() },
                    { "ImagenesProcesadas", replacements.Count.ToString() }
                });
        }

        var resultado = html;
        foreach (var (original, replacement) in replacements)
        {
            resultado = resultado.Replace(original, replacement);
        }

        return resultado;
    }

    private async Task<(string? Original, string? Replacement)> ProcesarEtiquetaImgConTimeoutAsync(
        Match match, 
        string baseUrl, 
        CancellationToken cancellationToken)
    {
        try
        {
            // Timeout individual de 15 segundos por imagen para dar tiempo a descargas grandes
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);
            
            var nuevaEtiqueta = await ProcesarEtiquetaImgAsync(match, baseUrl, linkedCts.Token);
            if (nuevaEtiqueta != null)
            {
                return (match.Value, nuevaEtiqueta);
            }
        }
        catch (OperationCanceledException)
        {
            // Continuar con la siguiente imagen sin bloquear
            _loggerEventGrid.Warning(
                "Timeout al procesar imagen individual, se mantendrá la URL original",
                new Dictionary<string, string>
                {
                    { "Src", match.Groups[2].Value }
                });
        }
        catch (Exception ex)
        {
            // Continuar con la siguiente imagen sin bloquear
            _loggerEventGrid.Warning(
                "Error al procesar imagen individual, se mantendrá la URL original",
                new Dictionary<string, string>
                {
                    { "Src", match.Groups[2].Value },
                    { ClavesLogging.Error, ex.Message }
                });
        }

        return (null, null);
    }

    private async Task<string?> ProcesarEtiquetaImgAsync(
        Match match, 
        string baseUrl, 
        CancellationToken cancellationToken)
    {
        var src = match.Groups[2].Value;

        // Si ya es Base64, no procesar
        if (src.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var nuevaSrc = await ObtenerNuevaSrcAsync(src, baseUrl, cancellationToken);
        if (string.IsNullOrWhiteSpace(nuevaSrc))
        {
            return null;
        }

        // Reemplazar solo el src, preservando otros atributos
        var nuevaEtiqueta = Regex.Replace(
            match.Value,
            @"src\s*=\s*[""']([^""']+)[""']",
            _ => $"src=\"{nuevaSrc}\"",
            RegexOptions.IgnoreCase,
            TimeSpan.FromSeconds(1));

        return nuevaEtiqueta;
    }

    private async Task<string?> ObtenerNuevaSrcAsync(
        string src, 
        string baseUrl, 
        CancellationToken cancellationToken)
    {
        try
        {
            // Si es URL HTTP completa, descargar y convertir a Base64
            if (EsUrlHttp(src))
            {
                return await DescargarImagenComoBase64Async(src, cancellationToken);
            }

            // Si contiene [@directorio], reemplazar y descargar
            if (src.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(baseUrl))
                {
                    return null;
                }

                var urlCompleta = src.Replace(ClavesJson.DirectorioPlaceholder, baseUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
                return await DescargarImagenComoBase64Async(urlCompleta, cancellationToken);
            }

            // Si es ruta relativa, construir URL completa y descargar
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                return null;
            }

            var rutaLimpia = src.TrimStart('.', '/');
            var urlFinal = baseUrl + rutaLimpia;
            return await DescargarImagenComoBase64Async(urlFinal, cancellationToken);
        }
        catch (Exception ex)
        {
            // Capturar cualquier excepción y retornar null para que el certificado se genere sin imágenes
            _loggerEventGrid.Warning(
                "Error al obtener nueva src para imagen, se mantendrá la URL original",
                new Dictionary<string, string>
                {
                    { "Src", src },
                    { ClavesLogging.Error, ex.Message }
                });
            return null;
        }
    }

    private static bool EsUrlHttp(string url)
    {
        return url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
               url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<string> ProcesarUrlsCssAsync(string html, string baseUrl, CancellationToken cancellationToken)
    {
        var cssUrlPattern = @"url\s*\(\s*[""']?([^""'()]+)[""']?\s*\)";
        var matches = Regex.Matches(html, cssUrlPattern, RegexOptions.IgnoreCase | RegexOptions.Multiline, TimeSpan.FromSeconds(1));

        if (matches.Count == 0)
        {
            return html;
        }

        var replacements = new List<(string Original, string Replacement)>();

        // Procesar URLs CSS en paralelo
        var tasks = new List<Task<(string? Original, string? Replacement)>>();

        foreach (Match match in matches)
        {
            tasks.Add(ProcesarUrlCssConTimeoutAsync(match, baseUrl, cancellationToken));
        }

        try
        {
            // Timeout total de 50 segundos para todas las URLs CSS
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(50));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            var resultados = await Task.WhenAll(tasks);

            foreach (var (original, replacement) in resultados)
            {
                if (original != null && replacement != null)
                {
                    replacements.Add((original, replacement));
                }
            }
        }
        catch (OperationCanceledException)
        {
            _loggerEventGrid.Warning(
                "Timeout al procesar URLs CSS, se usarán las que se pudieron descargar",
                new Dictionary<string, string>
                {
                    { "TotalUrls", matches.Count.ToString() },
                    { "UrlsProcesadas", replacements.Count.ToString() }
                });
        }

        var resultado = html;
        foreach (var (original, replacement) in replacements)
        {
            resultado = resultado.Replace(original, replacement);
        }

        return resultado;
    }

    private async Task<(string? Original, string? Replacement)> ProcesarUrlCssConTimeoutAsync(
        Match match,
        string baseUrl,
        CancellationToken cancellationToken)
    {
        try
        {
            var url = match.Groups[1].Value;

            // Si ya es Base64, no procesar
            if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                return (null, null);
            }

            string? urlFinal = null;

            // Si contiene [@directorio], reemplazar y descargar
            if (url.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(baseUrl))
                {
                    return (null, null);
                }

                urlFinal = url.Replace("[@directorio]", baseUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
            }
            // Si es URL HTTP completa, usar directamente
            else if (EsUrlHttp(url))
            {
                urlFinal = url;
            }
            // Si es ruta relativa, construir URL completa
            else
            {
                if (string.IsNullOrWhiteSpace(baseUrl))
                {
                    return (null, null);
                }

                var rutaLimpia = url.TrimStart('.', '/');
                urlFinal = baseUrl + rutaLimpia;
            }

            // Descargar y convertir a Base64 con timeout individual de 15 segundos
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            var base64 = await DescargarImagenComoBase64Async(urlFinal, linkedCts.Token);
            if (!string.IsNullOrWhiteSpace(base64))
            {
                return (match.Value, $"url('{base64}')");
            }
            return (null, null);
        }
        catch (OperationCanceledException)
        {
            _loggerEventGrid.Warning(
                "Timeout al procesar URL CSS individual, se mantendrá la URL original",
                new Dictionary<string, string>
                {
                    { "Url", match.Groups[1].Value }
                });
            return (null, null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al procesar URL CSS individual, se mantendrá la URL original",
                new Dictionary<string, string>
                {
                    { "Url", match.Groups[1].Value },
                    { ClavesLogging.Error, ex.Message }
                });
            return (null, null);
        }
    }

    private async Task<string> DescargarDesdeBlobStorageAsync(
        string urlImagen, 
        CancellationToken cancellationToken)
    {
        try
        {
            if (!Uri.TryCreate(urlImagen, UriKind.Absolute, out var uri))
            {
                _loggerEventGrid.Warning(
                    "No se pudo parsear la URL de la imagen",
                    new Dictionary<string, string>
                    {
                        { "Url", urlImagen }
                    });
                return string.Empty;
            }

            var segments = uri.Segments;
            
            if (segments.Length < 3)
            {
                _loggerEventGrid.Warning(
                    "La URL no tiene suficientes segmentos para extraer contenedor y blob",
                    new Dictionary<string, string>
                    {
                        { "Url", urlImagen },
                        { "Segmentos", segments.Length.ToString() }
                    });
                return string.Empty;
            }

            // Extraer contenedor y nombre del blob de la URL
            // Ejemplo: https://stblobnexsadev01.blob.core.windows.net/imagenes/ImagenesCertificados/1_1_1.png
            // segments[0] = "/"
            // segments[1] = "imagenes/"
            // segments[2+] = "ImagenesCertificados/1_1_1.png"
            var containerName = segments[1].TrimEnd('/');
            var blobName = string.Join("", segments.Skip(2)).TrimStart('/');

            _loggerEventGrid.Info(
                "Descargando imagen desde Blob Storage directamente con SDK de Azure",
                new Dictionary<string, string>
                {
                    { "Url", urlImagen },
                    { "Contenedor", containerName },
                    { "NombreBlob", blobName }
                });

            var connectionString = await _servicioKeyVault.ObtenerSecretoAsync(NombreSecretoConnectionString);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                _loggerEventGrid.Warning(
                    "No se pudo obtener la connection string de Blob Storage desde KeyVault",
                    new Dictionary<string, string>
                    {
                        { "NombreSecreto", NombreSecretoConnectionString }
                    });
                return string.Empty;
            }

            var blobServiceClient = new BlobServiceClient(connectionString);
            var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);
            
            using var memoryStream = new MemoryStream();
            await blobClient.DownloadToAsync(memoryStream, cancellationToken);
            var imageBytes = memoryStream.ToArray();

            if (imageBytes == null || imageBytes.Length == 0)
            {
                _loggerEventGrid.Warning(
                    "No se pudo obtener la imagen desde Blob Storage o está vacía",
                    new Dictionary<string, string>
                    {
                        { "Url", urlImagen },
                        { "Contenedor", containerName },
                        { "NombreBlob", blobName }
                    });
                return string.Empty;
            }

            var dataUri = ConvertirADataUri(imageBytes, blobName);

            _loggerEventGrid.Info(
                "Imagen descargada exitosamente desde Blob Storage",
                new Dictionary<string, string>
                {
                    { "Url", urlImagen },
                    { "Contenedor", containerName },
                    { "NombreBlob", blobName },
                    { "TamanioBytes", imageBytes.Length.ToString() }
                });

            return dataUri;
        }
        catch (OperationCanceledException)
        {
            _loggerEventGrid.Warning(
                "Timeout al descargar imagen desde Blob Storage, se mantendrá la URL original",
                new Dictionary<string, string>
                {
                    { "Url", urlImagen }
                });
            return string.Empty;
        }
        catch (Azure.RequestFailedException azureEx)
        {
            _loggerEventGrid.Warning(
                "Error al descargar imagen desde Blob Storage con Azure SDK, se mantendrá la URL original",
                new Dictionary<string, string>
                {
                    { "Url", urlImagen },
                    { "StatusCode", azureEx.Status.ToString() },
                    { "ErrorCode", azureEx.ErrorCode ?? string.Empty }
                });
            return string.Empty;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al descargar imagen desde Blob Storage, se mantendrá la URL original",
                ex,
                new Dictionary<string, string>
                {
                    { "Url", urlImagen }
                });
            return string.Empty;
        }
    }

    private async Task<string> DescargarDesdeUrlAsync(
        string urlImagen, 
        CancellationToken cancellationToken)
    {
        try
        {
            if (!Uri.TryCreate(urlImagen, UriKind.Absolute, out var uri))
            {
                return string.Empty;
            }

            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var response = await httpClient.GetAsync(urlImagen, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return string.Empty;
            }

            response.EnsureSuccessStatusCode();

            var imageBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            var mimeType = ObtenerMimeType(response.Content.Headers.ContentType?.MediaType, uri.AbsolutePath);

            var base64String = Convert.ToBase64String(imageBytes);
            var dataUri = $"data:{mimeType};base64,{base64String}";

            return dataUri;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al descargar imagen desde URL",
                ex,
                new Dictionary<string, string>
                {
                    { "Url", urlImagen }
                });
            return string.Empty;
        }
    }

    private static string ConvertirADataUri(byte[] imageBytes, string nombreArchivo)
    {
        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        var mimeType = ObtenerMimeTypePorExtension(extension);
        var base64String = Convert.ToBase64String(imageBytes);
        return $"data:{mimeType};base64,{base64String}";
    }

    private static string ObtenerMimeType(string? contentType, string path)
    {
        if (!string.IsNullOrWhiteSpace(contentType))
            return contentType;

        var extension = Path.GetExtension(path).ToLowerInvariant();
        return ObtenerMimeTypePorExtension(extension);
    }

    private static string ObtenerMimeTypePorExtension(string extension) => extension switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".svg" => "image/svg+xml",
        ".webp" => "image/webp",
        _ => "image/png"
    };
}

