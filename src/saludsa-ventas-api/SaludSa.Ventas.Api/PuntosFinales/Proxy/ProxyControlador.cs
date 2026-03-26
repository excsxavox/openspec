using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Api.PuntosFinales.Proxy;

/// <summary>
/// Controlador para endpoints de proxy
/// </summary>
[ApiController]
[Route("proxy")]
[Produces("text/html")]
public class ProxyControlador : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILoggerPort _loggerEventGrid;

    public ProxyControlador(
        IHttpClientFactory httpClientFactory,
        ILoggerPort loggerEventGrid)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene el contenido desde una URL externa (proxy)
    /// </summary>
    /// <param name="url">URL del recurso a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    [HttpGet]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK, "text/html")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetProxy(
        [FromQuery] string url,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return BadRequest(new { error = "El parámetro 'url' es requerido" });
        }

        // Validar que la URL sea válida
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || 
            (uri.Scheme != "http" && uri.Scheme != "https"))
        {
            return BadRequest(new { error = "La URL proporcionada no es válida. Debe ser una URL absoluta con protocolo http o https" });
        }

        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromSeconds(30);
            
            var response = await httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "text/html";
            var charset = response.Content.Headers.ContentType?.CharSet ?? "utf-8";
            
            return Content(content, $"{contentType}; charset={charset}");
        }
        catch (HttpRequestException ex)
        {
            _loggerEventGrid.Error(
                "Error HTTP al obtener contenido desde URL",
                ex,
                new Dictionary<string, string>
                {
                    { "Url", url },
                    { "Mensaje", ex.Message }
                });
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { error = "Error al obtener el contenido desde la URL", detail = ex.Message });
        }
        catch (TaskCanceledException ex)
        {
            _loggerEventGrid.Error(
                "Timeout al obtener contenido desde URL",
                ex,
                new Dictionary<string, string>
                {
                    { "Url", url }
                });
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { error = "Timeout al obtener el contenido", detail = "La solicitud tardó demasiado tiempo" });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener contenido desde URL",
                ex,
                new Dictionary<string, string>
                {
                    { "Url", url },
                    { "Mensaje", ex.Message }
                });
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { error = "Error al obtener el contenido", detail = ex.Message });
        }
    }
}
