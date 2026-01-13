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
            return string.Empty;

        // Si ya es Base64, retornar tal cual
        if (urlImagen.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return urlImagen;

        // Si es URL de Blob Storage, usar método específico
        if (urlImagen.Contains("blob.core.windows.net", StringComparison.OrdinalIgnoreCase))
        {
            return await DescargarDesdeBlobStorageAsync(urlImagen, cancellationToken);
        }

        // Para otras URLs, usar método genérico
        return await DescargarDesdeUrlAsync(urlImagen, cancellationToken);
    }

    public async Task<string> ProcesarImagenesEnHtmlAsync(
        string html, 
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        var baseUrl = ObtenerUrlBaseConSlash();
        if (string.IsNullOrWhiteSpace(baseUrl))
            return html;

        var htmlProcesado = html;

        // Procesar etiquetas <img>
        htmlProcesado = await ProcesarEtiquetasImgAsync(htmlProcesado, baseUrl, cancellationToken);

        // Procesar referencias CSS (background-image, url())
        htmlProcesado = ProcesarUrlsCss(htmlProcesado, baseUrl);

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
        var replacements = new List<(string Original, string Replacement)>();

        foreach (Match match in matches)
        {
            var nuevaEtiqueta = await ProcesarEtiquetaImgAsync(match, baseUrl, cancellationToken);
            if (nuevaEtiqueta != null)
            {
                replacements.Add((match.Value, nuevaEtiqueta));
            }
        }

        var resultado = html;
        foreach (var (original, replacement) in replacements)
        {
            resultado = resultado.Replace(original, replacement);
        }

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
            return null;

        var nuevaSrc = await ObtenerNuevaSrcAsync(src, baseUrl, cancellationToken);
        if (string.IsNullOrWhiteSpace(nuevaSrc))
            return null;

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
            return await DescargarImagenComoBase64Async(src, cancellationToken);
        }

        // Si contiene [@directorio], reemplazar y descargar
        if (src.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
        {
            var urlCompleta = src.Replace("[@directorio]", baseUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
            return await DescargarImagenComoBase64Async(urlCompleta, cancellationToken);
        }

        // Si es ruta relativa, construir URL completa y descargar
        var rutaLimpia = src.TrimStart('.', '/');
        var urlFinal = baseUrl + rutaLimpia;
        return await DescargarImagenComoBase64Async(urlFinal, cancellationToken);
    }

    private static bool EsUrlHttp(string url)
    {
        return url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
               url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    private static string ProcesarUrlsCss(string html, string baseUrl)
    {
        var cssUrlPattern = @"url\s*\(\s*[""']?([^""'()]+)[""']?\s*\)";

        return Regex.Replace(html, cssUrlPattern, match =>
        {
            var url = match.Groups[1].Value;

            // Si ya es URL completa o Base64, no cambiar
            if (EsUrlHttp(url) || url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                return match.Value;

            // Si contiene [@directorio], no cambiar (será procesado después)
            if (url.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
                return match.Value;

            // Convertir ruta relativa a URL completa
            var rutaLimpia = url.TrimStart('.', '/');
            return $"url('{baseUrl}{rutaLimpia}')";
        }, RegexOptions.IgnoreCase | RegexOptions.Multiline);
    }

    private async Task<string> DescargarDesdeBlobStorageAsync(
        string urlImagen, 
        CancellationToken cancellationToken)
    {
        try
        {
            if (!Uri.TryCreate(urlImagen, UriKind.Absolute, out var uri))
                return string.Empty;

            var segments = uri.Segments;
            if (segments.Length < 3)
                return string.Empty;

            var accountName = uri.Host.Split('.')[0];
            var containerName = segments[1].TrimEnd('/');
            var blobName = string.Join("", segments.Skip(2)).TrimStart('/');

            var imageBytes = await DescargarBytesAsync(urlImagen, accountName, containerName, blobName, cancellationToken);
            if (imageBytes == null || imageBytes.Length == 0)
                return string.Empty;

            return ConvertirADataUri(imageBytes, blobName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al descargar imagen desde Blob Storage: {Url}", urlImagen);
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
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var response = await httpClient.GetAsync(urlImagen, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsByteArrayAsync(cancellationToken);
        }
        catch (HttpRequestException)
        {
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
            var blobServiceClient = new BlobServiceClient(
                new Uri($"https://{accountName}.blob.core.windows.net"),
                new DefaultAzureCredential());

            var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);

            using var memoryStream = new MemoryStream();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(10));

            await blobClient.DownloadToAsync(memoryStream, cts.Token);
            return memoryStream.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al descargar con Managed Identity: {BlobName}", blobName);
            return null;
        }
    }

    private async Task<string> DescargarDesdeUrlAsync(
        string urlImagen, 
        CancellationToken cancellationToken)
    {
        try
        {
            if (!Uri.TryCreate(urlImagen, UriKind.Absolute, out var uri))
                return string.Empty;

            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var response = await httpClient.GetAsync(urlImagen, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return string.Empty;

            response.EnsureSuccessStatusCode();

            var imageBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            var mimeType = ObtenerMimeType(response.Content.Headers.ContentType?.MediaType, uri.AbsolutePath);

            var base64String = Convert.ToBase64String(imageBytes);
            return $"data:{mimeType};base64,{base64String}";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al descargar imagen desde URL: {Url}", urlImagen);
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

