using System.Net;
using System.Text.RegularExpressions;
using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de imágenes.
/// Maneja la descarga desde Blob Storage y URLs externas.
/// </summary>
public class ServicioImagenes : IServicioImagenes
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ServicioImagenes> _logger;
    private readonly string _urlBaseCdn;

    public ServicioImagenes(
        IConfiguration configuration,
        ILogger<ServicioImagenes> logger)
    {
        _configuration = configuration;
        _logger = logger;
        _urlBaseCdn = configuration["CDN:BaseUrl"] ?? string.Empty;
    }

    public string ObtenerUrlBaseCdn() => _urlBaseCdn;

    public async Task<string> DescargarImagenComoBase64Async(
        string urlImagen, 
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(urlImagen))
        {
            _logger.LogDebug("DescargarImagenComoBase64Async: URL de imagen vacía o nula");
            return string.Empty;
        }

        // Si ya es Base64, retornar tal cual
        if (urlImagen.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogDebug("DescargarImagenComoBase64Async: La imagen ya está en formato Base64, omitiendo descarga");
            return urlImagen;
        }

        // Si es URL de Blob Storage, usar método específico
        if (urlImagen.Contains("blob.core.windows.net", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation("DescargarImagenComoBase64Async: Detectada URL de Blob Storage: {Url}", urlImagen);
            return await DescargarDesdeBlobStorageAsync(urlImagen, cancellationToken);
        }

        // Para otras URLs, usar método genérico
        _logger.LogInformation("DescargarImagenComoBase64Async: Descargando imagen desde URL genérica: {Url}", urlImagen);
        return await DescargarDesdeUrlAsync(urlImagen, cancellationToken);
    }

    public async Task<string> ProcesarImagenesEnHtmlAsync(
        string html, 
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(html))
        {
            _logger.LogDebug("ProcesarImagenesEnHtmlAsync: HTML vacío o nulo, omitiendo procesamiento");
            return html;
        }

        var baseUrl = ObtenerUrlBaseConSlash();
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            _logger.LogWarning(
                "ProcesarImagenesEnHtmlAsync: CDN:BaseUrl no está configurado. Solo se procesarán URLs completas (HTTP/HTTPS/Blob Storage). " +
                "Las rutas relativas no se procesarán. HTML length: {Length}", html.Length);
        }
        else
        {
            _logger.LogInformation(
                "ProcesarImagenesEnHtmlAsync: Iniciando procesamiento de imágenes. BaseUrl: {BaseUrl}, HTML length: {Length}",
                baseUrl, html.Length);
        }

        var htmlProcesado = html;

        // Procesar etiquetas <img> - procesa URLs completas incluso sin baseUrl
        htmlProcesado = await ProcesarEtiquetasImgAsync(htmlProcesado, baseUrl, cancellationToken);

        // Procesar referencias CSS (background-image, url())
        // Solo procesa rutas relativas si hay baseUrl, pero URLs completas siempre
        htmlProcesado = ProcesarUrlsCss(htmlProcesado, baseUrl);

        _logger.LogInformation(
            "ProcesarImagenesEnHtmlAsync: Procesamiento completado. HTML procesado length: {Length}",
            htmlProcesado.Length);

        return htmlProcesado;
    }

    private string ObtenerUrlBaseConSlash()
    {
        var baseUrl = _urlBaseCdn;
        if (string.IsNullOrWhiteSpace(baseUrl))
            return string.Empty;

        return baseUrl.EndsWith("/") ? baseUrl : baseUrl + "/";
    }

    private async Task<string> ProcesarEtiquetasImgAsync(
        string html, 
        string baseUrl, 
        CancellationToken cancellationToken)
    {
        var imgPattern = @"<img\s+([^>]*?)src\s*=\s*[""']([^""']+)[""']([^>]*?)>";
        var matches = Regex.Matches(html, imgPattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);
        
        _logger.LogInformation(
            "ProcesarEtiquetasImgAsync: Encontradas {Count} etiquetas <img> en el HTML",
            matches.Count);

        var replacements = new List<(string Original, string Replacement)>();

        for (int i = 0; i < matches.Count; i++)
        {
            var match = matches[i];
            var src = match.Groups[2].Value;
            _logger.LogInformation(
                "ProcesarEtiquetasImgAsync: Procesando imagen {Index}/{Total}: {Src}",
                i + 1, matches.Count, src);

            var nuevaEtiqueta = await ProcesarEtiquetaImgAsync(match, baseUrl, cancellationToken);
            if (nuevaEtiqueta != null)
            {
                replacements.Add((match.Value, nuevaEtiqueta));
                _logger.LogInformation(
                    "ProcesarEtiquetasImgAsync: Imagen {Index} procesada exitosamente. Nueva src: {NuevaSrc} (primeros 50 chars)",
                    i + 1, nuevaEtiqueta.Length > 50 ? nuevaEtiqueta.Substring(0, 50) + "..." : nuevaEtiqueta);
            }
            else
            {
                _logger.LogWarning(
                    "ProcesarEtiquetasImgAsync: No se pudo procesar la imagen {Index}. Src original: {Src}",
                    i + 1, src);
            }
        }

        var resultado = html;
        foreach (var (original, replacement) in replacements)
        {
            resultado = resultado.Replace(original, replacement);
        }

        _logger.LogInformation(
            "ProcesarEtiquetasImgAsync: Total de imágenes procesadas: {Procesadas}/{Total}",
            replacements.Count, matches.Count);

        return resultado;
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
            _logger.LogDebug("ProcesarEtiquetaImgAsync: Imagen ya está en Base64, omitiendo: {Src} (primeros 50 chars)", 
                src.Length > 50 ? src.Substring(0, 50) + "..." : src);
            return null;
        }

        var nuevaSrc = await ObtenerNuevaSrcAsync(src, baseUrl, cancellationToken);
        if (string.IsNullOrWhiteSpace(nuevaSrc))
        {
            _logger.LogWarning(
                "ProcesarEtiquetaImgAsync: No se pudo obtener nueva src para: {Src}",
                src);
            return null;
        }

        // Reemplazar solo el src, preservando otros atributos
        var nuevaEtiqueta = Regex.Replace(
            match.Value,
            @"src\s*=\s*[""']([^""']+)[""']",
            _ => $"src=\"{nuevaSrc}\"",
            RegexOptions.IgnoreCase);

        return nuevaEtiqueta;
    }

    private async Task<string?> ObtenerNuevaSrcAsync(
        string src, 
        string baseUrl, 
        CancellationToken cancellationToken)
    {
        // Si es URL HTTP completa, descargar y convertir a Base64
        if (EsUrlHttp(src))
        {
            _logger.LogInformation("ObtenerNuevaSrcAsync: URL HTTP completa detectada: {Src}", src);
            return await DescargarImagenComoBase64Async(src, cancellationToken);
        }

        // Si contiene [@directorio], reemplazar y descargar
        if (src.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                _logger.LogWarning(
                    "ObtenerNuevaSrcAsync: Imagen contiene [@directorio] pero CDN:BaseUrl no está configurado. Src: {Src}",
                    src);
                return null;
            }

            var urlCompleta = src.Replace("[@directorio]", baseUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
            _logger.LogInformation(
                "ObtenerNuevaSrcAsync: Reemplazando [@directorio] con baseUrl. Original: {Src}, Nueva: {UrlCompleta}",
                src, urlCompleta);
            return await DescargarImagenComoBase64Async(urlCompleta, cancellationToken);
        }

        // Si es ruta relativa, construir URL completa y descargar
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            _logger.LogWarning(
                "ObtenerNuevaSrcAsync: Ruta relativa detectada pero CDN:BaseUrl no está configurado. No se puede procesar: {Src}",
                src);
            return null;
        }

        var rutaLimpia = src.TrimStart('.', '/');
        var urlFinal = baseUrl + rutaLimpia;
        _logger.LogInformation(
            "ObtenerNuevaSrcAsync: Construyendo URL completa para ruta relativa. Original: {Src}, Nueva: {UrlFinal}",
            src, urlFinal);
        return await DescargarImagenComoBase64Async(urlFinal, cancellationToken);
    }

    private static bool EsUrlHttp(string url)
    {
        return url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
               url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    private string ProcesarUrlsCss(string html, string baseUrl)
    {
        var cssUrlPattern = @"url\s*\(\s*[""']?([^""'()]+)[""']?\s*\)";
        var matches = Regex.Matches(html, cssUrlPattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);

        _logger.LogInformation(
            "ProcesarUrlsCss: Encontradas {Count} referencias CSS url() en el HTML",
            matches.Count);

        var replacements = 0;
        var resultado = Regex.Replace(html, cssUrlPattern, match =>
        {
            var url = match.Groups[1].Value;

            // Si ya es URL completa o Base64, no cambiar
            if (EsUrlHttp(url) || url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("ProcesarUrlsCss: URL CSS ya es completa o Base64, omitiendo: {Url}", url);
                return match.Value;
            }

            // Si contiene [@directorio], no cambiar (será procesado después)
            if (url.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("ProcesarUrlsCss: URL CSS contiene [@directorio], omitiendo: {Url}", url);
                return match.Value;
            }

            // Convertir ruta relativa a URL completa
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                _logger.LogWarning(
                    "ProcesarUrlsCss: Ruta relativa detectada pero CDN:BaseUrl no está configurado. No se puede procesar: {Url}",
                    url);
                return match.Value;
            }

            var rutaLimpia = url.TrimStart('.', '/');
            var urlFinal = $"{baseUrl}{rutaLimpia}";
            replacements++;
            _logger.LogInformation(
                "ProcesarUrlsCss: Reemplazando ruta relativa. Original: {Url}, Nueva: {UrlFinal}",
                url, urlFinal);

            return $"url('{urlFinal}')";
        }, RegexOptions.IgnoreCase | RegexOptions.Multiline);

        _logger.LogInformation(
            "ProcesarUrlsCss: Procesamiento completado. Referencias procesadas: {Procesadas}/{Total}",
            replacements, matches.Count);

        return resultado;
    }

    private async Task<string> DescargarDesdeBlobStorageAsync(
        string urlImagen, 
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("DescargarDesdeBlobStorageAsync: Iniciando descarga desde Blob Storage: {Url}", urlImagen);

            if (!Uri.TryCreate(urlImagen, UriKind.Absolute, out var uri))
            {
                _logger.LogWarning("DescargarDesdeBlobStorageAsync: URL inválida: {Url}", urlImagen);
                return string.Empty;
            }

            var segments = uri.Segments;
            if (segments.Length < 3)
            {
                _logger.LogWarning(
                    "DescargarDesdeBlobStorageAsync: URL de Blob Storage no tiene suficientes segmentos. Segmentos: {Count}, URL: {Url}",
                    segments.Length, urlImagen);
                return string.Empty;
            }

            var accountName = uri.Host.Split('.')[0];
            var containerName = segments[1].TrimEnd('/');
            var blobName = string.Join("", segments.Skip(2)).TrimStart('/');

            _logger.LogInformation(
                "DescargarDesdeBlobStorageAsync: Parseado exitoso - Account: {Account}, Container: {Container}, Blob: {Blob}",
                accountName, containerName, blobName);

            var imageBytes = await DescargarBytesAsync(urlImagen, accountName, containerName, blobName, cancellationToken);
            if (imageBytes == null || imageBytes.Length == 0)
            {
                _logger.LogWarning(
                    "DescargarDesdeBlobStorageAsync: No se pudieron descargar bytes o el archivo está vacío. Blob: {Blob}",
                    blobName);
                return string.Empty;
            }

            _logger.LogInformation(
                "DescargarDesdeBlobStorageAsync: Imagen descargada exitosamente. Tamaño: {Tamaño} bytes, Blob: {Blob}",
                imageBytes.Length, blobName);

            var dataUri = ConvertirADataUri(imageBytes, blobName);
            _logger.LogInformation(
                "DescargarDesdeBlobStorageAsync: Conversión a Data URI completada. Tamaño Data URI: {Tamaño} chars",
                dataUri.Length);

            return dataUri;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DescargarDesdeBlobStorageAsync: Error al descargar imagen desde Blob Storage: {Url}", urlImagen);
            return string.Empty;
        }
    }

    private async Task<byte[]?> DescargarBytesAsync(
        string urlImagen,
        string accountName,
        string containerName,
        string blobName,
        CancellationToken cancellationToken)
    {
        // Primero intentar con HTTP público
        try
        {
            _logger.LogInformation(
                "DescargarBytesAsync: Intentando descarga HTTP pública para: {Blob}",
                blobName);

            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var response = await httpClient.GetAsync(urlImagen, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning(
                    "DescargarBytesAsync: Blob no encontrado (404) con HTTP público: {Blob}",
                    blobName);
                return null;
            }

            response.EnsureSuccessStatusCode();
            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            
            _logger.LogInformation(
                "DescargarBytesAsync: Descarga HTTP pública exitosa. Tamaño: {Tamaño} bytes, Blob: {Blob}",
                bytes.Length, blobName);

            return bytes;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(
                ex,
                "DescargarBytesAsync: Error en descarga HTTP pública, intentando con Managed Identity. Blob: {Blob}",
                blobName);

            // Intentar con Managed Identity
            return await DescargarConManagedIdentityAsync(accountName, containerName, blobName, cancellationToken);
        }
    }

    private async Task<byte[]?> DescargarConManagedIdentityAsync(
        string accountName,
        string containerName,
        string blobName,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "DescargarConManagedIdentityAsync: Iniciando descarga con Managed Identity. Account: {Account}, Container: {Container}, Blob: {Blob}",
                accountName, containerName, blobName);

            var blobServiceClient = new BlobServiceClient(
                new Uri($"https://{accountName}.blob.core.windows.net"),
                new DefaultAzureCredential());

            var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);

            using var memoryStream = new MemoryStream();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(10));

            await blobClient.DownloadToAsync(memoryStream, cts.Token);
            var bytes = memoryStream.ToArray();

            _logger.LogInformation(
                "DescargarConManagedIdentityAsync: Descarga exitosa con Managed Identity. Tamaño: {Tamaño} bytes, Blob: {Blob}",
                bytes.Length, blobName);

            return bytes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DescargarConManagedIdentityAsync: Error al descargar con Managed Identity: {BlobName}", blobName);
            return null;
        }
    }

    private async Task<string> DescargarDesdeUrlAsync(
        string urlImagen, 
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("DescargarDesdeUrlAsync: Iniciando descarga desde URL: {Url}", urlImagen);

            if (!Uri.TryCreate(urlImagen, UriKind.Absolute, out var uri))
            {
                _logger.LogWarning("DescargarDesdeUrlAsync: URL inválida: {Url}", urlImagen);
                return string.Empty;
            }

            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var response = await httpClient.GetAsync(urlImagen, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning("DescargarDesdeUrlAsync: Imagen no encontrada (404): {Url}", urlImagen);
                return string.Empty;
            }

            response.EnsureSuccessStatusCode();

            var imageBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            var mimeType = ObtenerMimeType(response.Content.Headers.ContentType?.MediaType, uri.AbsolutePath);

            _logger.LogInformation(
                "DescargarDesdeUrlAsync: Imagen descargada exitosamente. Tamaño: {Tamaño} bytes, MimeType: {MimeType}, URL: {Url}",
                imageBytes.Length, mimeType, urlImagen);

            var base64String = Convert.ToBase64String(imageBytes);
            var dataUri = $"data:{mimeType};base64,{base64String}";

            _logger.LogInformation(
                "DescargarDesdeUrlAsync: Conversión a Data URI completada. Tamaño Data URI: {Tamaño} chars",
                dataUri.Length);

            return dataUri;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DescargarDesdeUrlAsync: Error al descargar imagen desde URL: {Url}", urlImagen);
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

