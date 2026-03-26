using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using ClavesLogging = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using ClavesJson = SaludSa.Ventas.Infraestructura.Constantes.ClavesJson;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio de imágenes optimizado para certificados.
/// Descarga imágenes desde Blob Storage y URLs externas, las convierte a Base64 y las cachea en memoria por request.
/// </summary>
public partial class ServicioImagenes : IServicioImagenes
{
    private const int TIMEOUT_INDIVIDUAL_SEGUNDOS = 5;
    private const int TIMEOUT_TOTAL_SEGUNDOS = 20;
    private const int TIMEOUT_BLOB_SEGUNDOS = 10;
    private const int TIMEOUT_HTTP_SEGUNDOS = 5;

    private readonly ILoggerPort _loggerEventGrid;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly BlobServiceClient _blobServiceClient;
    private readonly string _urlBaseCdn;
    private readonly string _urlMarcaAgua;
    private readonly ConcurrentDictionary<string, string> _cacheImagenes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Inicializa el servicio de imágenes. Pre-carga BlobServiceClient y CDN URL desde Key Vault una sola vez.
    /// </summary>
    public ServicioImagenes(
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        ILoggerPort loggerEventGrid,
        IHostEnvironment environment,
        IHttpClientFactory httpClientFactory)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));

        _urlBaseCdn = ObtenerUrlBaseCdnDesdeKeyVault(configuration, servicioKeyVault, environment);
        _urlMarcaAgua = configuration["BlobStorage:UrlMarcaAgua"] ?? string.Empty;
        _blobServiceClient = CrearBlobServiceClient(configuration, servicioKeyVault);
    }

    /// <inheritdoc />
    public string ObtenerUrlBaseCdn() => _urlBaseCdn;

    /// <inheritdoc />
    public string ObtenerUrlMarcaAgua() => _urlMarcaAgua;

    /// <inheritdoc />
    public async Task<string> DescargarImagenComoBase64Async(
        string urlImagen,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(urlImagen))
            return string.Empty;

        if (urlImagen.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return urlImagen;

        if (_cacheImagenes.TryGetValue(urlImagen, out var cacheado))
            return cacheado;

        var resultado = urlImagen.Contains("blob.core.windows.net", StringComparison.OrdinalIgnoreCase)
            ? await DescargarDesdeBlobStorageAsync(urlImagen, cancellationToken)
            : await DescargarDesdeUrlAsync(urlImagen, cancellationToken);

        if (!string.IsNullOrEmpty(resultado))
            _cacheImagenes.TryAdd(urlImagen, resultado);

        return resultado;
    }

    /// <inheritdoc />
    public async Task<string> ProcesarImagenesEnHtmlAsync(
        string html,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        var baseUrl = ObtenerUrlBaseConSlash();

        html = await ProcesarEtiquetasImgAsync(html, baseUrl, cancellationToken);
        html = await ProcesarUrlsCssAsync(html, baseUrl, cancellationToken);

        return html;
    }

    #region Procesamiento de HTML

    private async Task<string> ProcesarEtiquetasImgAsync(
        string html,
        string baseUrl,
        CancellationToken cancellationToken)
    {
        var matches = RegexImgTag().Matches(html);
        if (matches.Count == 0)
            return html;

        var reemplazos = await ProcesarMatchesEnParaleloAsync(
            matches,
            (match, ct) => ProcesarEtiquetaImgIndividualAsync(match, baseUrl, ct),
            cancellationToken);

        return AplicarReemplazos(html, reemplazos);
    }

    private async Task<string> ProcesarUrlsCssAsync(
        string html,
        string baseUrl,
        CancellationToken cancellationToken)
    {
        var matches = RegexCssUrl().Matches(html);
        if (matches.Count == 0)
            return html;

        var reemplazos = await ProcesarMatchesEnParaleloAsync(
            matches,
            (match, ct) => ProcesarUrlCssIndividualAsync(match, baseUrl, ct),
            cancellationToken);

        return AplicarReemplazos(html, reemplazos);
    }

    private async Task<List<(string Original, string Reemplazo)>> ProcesarMatchesEnParaleloAsync(
        MatchCollection matches,
        Func<Match, CancellationToken, Task<(string? Original, string? Reemplazo)>> procesador,
        CancellationToken cancellationToken)
    {
        var reemplazos = new List<(string Original, string Reemplazo)>();

        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(TIMEOUT_TOTAL_SEGUNDOS));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        var tareas = matches.Cast<Match>()
            .Select(match => ProcesarConTimeoutIndividualAsync(match, procesador, linkedCts.Token))
            .ToList();

        try
        {
            var resultados = await Task.WhenAll(tareas);
            foreach (var (original, reemplazo) in resultados)
            {
                if (original != null && reemplazo != null)
                    reemplazos.Add((original, reemplazo));
            }
        }
        catch (OperationCanceledException)
        {
            _loggerEventGrid.Warning(
                "Timeout al procesar imágenes en HTML",
                new Dictionary<string, string>
                {
                    { "Total", matches.Count.ToString() },
                    { "Procesadas", reemplazos.Count.ToString() }
                });
        }

        return reemplazos;
    }

    private async Task<(string? Original, string? Reemplazo)> ProcesarConTimeoutIndividualAsync(
        Match match,
        Func<Match, CancellationToken, Task<(string? Original, string? Reemplazo)>> procesador,
        CancellationToken cancellationToken)
    {
        try
        {
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(TIMEOUT_INDIVIDUAL_SEGUNDOS));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);
            return await procesador(match, linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            return (null, null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al procesar imagen en HTML",
                new Dictionary<string, string>
                {
                    { "Src", match.Groups.Count > 2 ? match.Groups[2].Value : match.Groups[1].Value },
                    { ClavesLogging.Error, ex.Message }
                });
            return (null, null);
        }
    }

    private async Task<(string? Original, string? Reemplazo)> ProcesarEtiquetaImgIndividualAsync(
        Match match,
        string baseUrl,
        CancellationToken cancellationToken)
    {
        var src = match.Groups[2].Value;
        if (src.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return (null, null);

        var nuevaSrc = await ResolverYDescargarUrlAsync(src, baseUrl, cancellationToken);
        if (string.IsNullOrWhiteSpace(nuevaSrc))
            return (null, null);

        var nuevaEtiqueta = RegexSrcAttr().Replace(match.Value, _ => $"src=\"{nuevaSrc}\"");
        return (match.Value, nuevaEtiqueta);
    }

    private async Task<(string? Original, string? Reemplazo)> ProcesarUrlCssIndividualAsync(
        Match match,
        string baseUrl,
        CancellationToken cancellationToken)
    {
        var url = match.Groups[1].Value;
        if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return (null, null);

        var urlFinal = ResolverUrl(url, baseUrl);
        if (urlFinal == null)
            return (null, null);

        var base64 = await DescargarImagenComoBase64Async(urlFinal, cancellationToken);
        if (string.IsNullOrWhiteSpace(base64))
            return (null, null);

        return (match.Value, $"url('{base64}')");
    }

    #endregion

    #region Resolución de URLs

    private static string? ResolverUrl(string url, string baseUrl)
    {
        if (url.Contains("[@directorio]", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(baseUrl)
                ? null
                : url.Replace(ClavesJson.DirectorioPlaceholder, baseUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
        }

        if (EsUrlHttp(url))
            return url;

        if (string.IsNullOrWhiteSpace(baseUrl))
            return null;

        return baseUrl + url.TrimStart('.', '/');
    }

    private async Task<string?> ResolverYDescargarUrlAsync(
        string src,
        string baseUrl,
        CancellationToken cancellationToken)
    {
        try
        {
            var urlFinal = ResolverUrl(src, baseUrl);
            if (urlFinal == null)
                return null;

            return await DescargarImagenComoBase64Async(urlFinal, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al resolver y descargar imagen",
                new Dictionary<string, string>
                {
                    { "Src", src },
                    { ClavesLogging.Error, ex.Message }
                });
            return null;
        }
    }

    #endregion

    #region Descargas

    private async Task<string> DescargarDesdeBlobStorageAsync(
        string urlImagen,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!Uri.TryCreate(urlImagen, UriKind.Absolute, out var uri) || uri.Segments.Length < 3)
                return string.Empty;

            var containerName = uri.Segments[1].TrimEnd('/');
            var blobName = string.Join("", uri.Segments.Skip(2)).TrimStart('/');

            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(TIMEOUT_BLOB_SEGUNDOS));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);

            using var memoryStream = new MemoryStream();
            await blobClient.DownloadToAsync(memoryStream, linkedCts.Token);
            var imageBytes = memoryStream.ToArray();

            return imageBytes.Length == 0
                ? string.Empty
                : ConvertirADataUri(imageBytes, blobName);
        }
        catch (OperationCanceledException)
        {
            return string.Empty;
        }
        catch (Azure.RequestFailedException)
        {
            return string.Empty;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al descargar imagen desde Blob Storage",
                ex);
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
                return string.Empty;

            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(TIMEOUT_HTTP_SEGUNDOS));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            var httpClient = _httpClientFactory.CreateClient("ImagenesExternas");
            var response = await httpClient.GetAsync(urlImagen, linkedCts.Token);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return string.Empty;

            response.EnsureSuccessStatusCode();

            var imageBytes = await response.Content.ReadAsByteArrayAsync(linkedCts.Token);
            var mimeType = ObtenerMimeType(response.Content.Headers.ContentType?.MediaType, uri.AbsolutePath);

            return $"data:{mimeType};base64,{Convert.ToBase64String(imageBytes)}";
        }
        catch (OperationCanceledException)
        {
            return string.Empty;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al descargar imagen desde URL",
                ex);
            return string.Empty;
        }
    }

    #endregion

    #region Utilidades

    private string ObtenerUrlBaseConSlash()
    {
        if (string.IsNullOrWhiteSpace(_urlBaseCdn))
            return string.Empty;

        return _urlBaseCdn.EndsWith('/') ? _urlBaseCdn : _urlBaseCdn + "/";
    }

    private static bool EsUrlHttp(string url) =>
        url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    private static string ConvertirADataUri(byte[] imageBytes, string nombreArchivo)
    {
        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        var mimeType = ObtenerMimeTypePorExtension(extension);
        return $"data:{mimeType};base64,{Convert.ToBase64String(imageBytes)}";
    }

    private static string ObtenerMimeType(string? contentType, string path)
    {
        if (!string.IsNullOrWhiteSpace(contentType))
            return contentType;

        return ObtenerMimeTypePorExtension(Path.GetExtension(path).ToLowerInvariant());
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

    private static string AplicarReemplazos(string html, List<(string Original, string Reemplazo)> reemplazos)
    {
        foreach (var (original, reemplazo) in reemplazos)
            html = html.Replace(original, reemplazo);

        return html;
    }

    #endregion

    #region Inicialización (constructor helpers)

    private static string ObtenerUrlBaseCdnDesdeKeyVault(
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault,
        IHostEnvironment environment)
    {
        const string nombreSecretoConfiguracion = "CDNBaseUrlSecret";

        var nombreSecretoReal = Environment.GetEnvironmentVariable(nombreSecretoConfiguracion);

        if (string.IsNullOrEmpty(nombreSecretoReal) && environment.IsDevelopment())
            nombreSecretoReal = configuration["KeyVault:CDNBaseUrlSecret"];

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

        return cdnBaseUrl;
    }

    private static BlobServiceClient CrearBlobServiceClient(
        IConfiguration configuration,
        IServicioKeyVault servicioKeyVault)
    {
        var nombreSecreto = configuration["KeyVault:BlobStorageConnectionSecret"]
            ?? throw new InvalidOperationException(
                "KeyVault:BlobStorageConnectionSecret no está configurado. " +
                "Agregue en appsettings la clave KeyVault:BlobStorageConnectionSecret con el nombre del secreto en Key Vault.");

        var connectionString = servicioKeyVault.ObtenerSecretoAsync(nombreSecreto)
            .GetAwaiter()
            .GetResult();

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"No se encontró el secreto '{nombreSecreto}' en Key Vault o está vacío. " +
                "Es requerido para descargar imágenes de Blob Storage.");
        }

        return new BlobServiceClient(connectionString);
    }

    #endregion

    #region Regex compilados

    [GeneratedRegex(
        @"<img\s+([^>]*?)src\s*=\s*[""']([^""']+)[""']([^>]*?)>",
        RegexOptions.IgnoreCase | RegexOptions.Multiline,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex RegexImgTag();

    [GeneratedRegex(
        @"url\s*\(\s*[""']?([^""'()]+)[""']?\s*\)",
        RegexOptions.IgnoreCase | RegexOptions.Multiline,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex RegexCssUrl();

    [GeneratedRegex(
        @"src\s*=\s*[""']([^""']+)[""']",
        RegexOptions.IgnoreCase,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex RegexSrcAttr();

    #endregion
}
