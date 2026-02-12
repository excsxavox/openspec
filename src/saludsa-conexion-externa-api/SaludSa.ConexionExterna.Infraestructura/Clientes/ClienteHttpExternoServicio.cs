using System.Net.Http.Headers;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Infraestructura.Clientes;

/// <summary>
/// Encabezados HTTP hop-by-hop que no deben reenviarse al cliente.
/// </summary>
internal static class EncabezadosHopByHop
{
    private static readonly HashSet<string> Excluidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection", "Keep-Alive", "Proxy-Authenticate", "Proxy-Authorization",
        "TE", "Trailers", "Transfer-Encoding", "Upgrade"
    };

    public static bool DebeExcluirse(string nombre) => Excluidos.Contains(nombre);
}

/// <summary>
/// Implementación del cliente HTTP para llamadas a endpoints externos.
/// </summary>
public class ClienteHttpExternoServicio : IClienteHttpExterno
{
    private readonly IHttpClientFactory _httpClientFactory;

    /// <summary>
    /// Inicializa el servicio con la factoría de HttpClient.
    /// </summary>
    /// <param name="httpClientFactory">Factoría para crear instancias de HttpClient.</param>
    public ClienteHttpExternoServicio(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
    }

    /// <inheritdoc />
    public async Task<LlamadaExternaRespuesta> EjecutarAsync(
        LlamadaExternaRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("La URL debe ser absoluta con protocolo http o https.", nameof(request));
        }

        var httpClient = _httpClientFactory.CreateClient("ConexionExterna");
        httpClient.Timeout = TimeSpan.FromSeconds(Math.Clamp(request.TimeoutSegundos, 1, 300));

        var httpRequest = CrearHttpRequest(request, uri);

        var response = await httpClient.SendAsync(httpRequest, cancellationToken);

        return await ConstruirRespuestaAsync(response, cancellationToken);
    }

    private static HttpRequestMessage CrearHttpRequest(LlamadaExternaRequest request, Uri uri)
    {
        var metodo = NormalizarMetodo(request.Metodo);
        var httpRequest = new HttpRequestMessage(metodo, uri);

        if (DebeIncluirCuerpo(metodo) && !string.IsNullOrEmpty(request.Cuerpo))
        {
            var contentType = request.ContentType ?? "application/json";
            httpRequest.Content = new StringContent(request.Cuerpo, System.Text.Encoding.UTF8, contentType);
        }

        if (request.Encabezados != null)
        {
            foreach (var (nombre, valor) in request.Encabezados)
            {
                if (string.IsNullOrWhiteSpace(nombre)) continue;

                if (EsEncabezadoContenido(nombre) && httpRequest.Content != null)
                {
                    httpRequest.Content.Headers.TryAddWithoutValidation(nombre, valor);
                }
                else if (!EsEncabezadoContenido(nombre))
                {
                    httpRequest.Headers.TryAddWithoutValidation(nombre, valor);
                }
            }
        }

        return httpRequest;
    }

    private static HttpMethod NormalizarMetodo(string metodo)
    {
        return metodo?.ToUpperInvariant() switch
        {
            "GET" => HttpMethod.Get,
            "POST" => HttpMethod.Post,
            "PUT" => HttpMethod.Put,
            "DELETE" => HttpMethod.Delete,
            "PATCH" => HttpMethod.Patch,
            "HEAD" => HttpMethod.Head,
            "OPTIONS" => HttpMethod.Options,
            _ => HttpMethod.Get
        };
    }

    private static bool DebeIncluirCuerpo(HttpMethod metodo)
    {
        return metodo == HttpMethod.Post || metodo == HttpMethod.Put || metodo == HttpMethod.Patch;
    }

    private static bool EsEncabezadoContenido(string nombre)
    {
        return string.Equals(nombre, "Content-Type", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(nombre, "Content-Length", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<LlamadaExternaRespuesta> ConstruirRespuestaAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var encabezados = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var header in response.Headers.Concat(response.Content.Headers))
        {
            if (EncabezadosHopByHop.DebeExcluirse(header.Key)) continue;
            var valor = string.Join(", ", header.Value);
            encabezados[header.Key] = valor;
        }

        var contenido = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var tipoContenido = response.Content.Headers.ContentType?.MediaType;

        return new LlamadaExternaRespuesta
        {
            CodigoEstado = (int)response.StatusCode,
            Encabezados = encabezados,
            Contenido = contenido,
            TipoContenido = tipoContenido
        };
    }
}
